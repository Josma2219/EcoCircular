using System.Globalization;
using System.Text;
using System.Text.Json;

namespace EcoCircular.Web.Services.Backend;

// Generador PDF sin paquetes NuGet adicionales. Documento tabular de varias páginas.
// Se genera desde el resumen filtrado en SQL Server; no desde datos del navegador.
public static class PdfInformeService
{
    private static string Safe(string? value)
    {
        var chars=(value??"").Normalize(NormalizationForm.FormC)
            .Replace("₂","2").Replace("₃","3").Replace("€","EUR")
            .Replace("—","-").Replace("–","-").Replace("•","-")
            .Replace("“","\"").Replace("”","\"").Replace("’","'");
        return new string(chars.Where(c=>c=='\n' || (c>=32 && c<=255)).ToArray());
    }
    private static string Escape(string s)=>Safe(s).Replace("\\","\\\\").Replace("(","\\(").Replace(")","\\)").Replace("\n"," ");
    private static string Value(JsonElement o,string name)
    {
        if(o.ValueKind!=JsonValueKind.Object || !o.TryGetProperty(name,out var v) || v.ValueKind is JsonValueKind.Null or JsonValueKind.Undefined)return "-";
        if(v.ValueKind==JsonValueKind.Number && v.TryGetDecimal(out var n))return n.ToString("N2",CultureInfo.GetCultureInfo("es-CR"));
        return v.ToString();
    }
    public static byte[] Crear(object resumen,string titulo)
    {
        var data=JsonSerializer.SerializeToElement(resumen,new JsonSerializerOptions{PropertyNamingPolicy=JsonNamingPolicy.CamelCase});
        var lines=new List<string>{Safe(titulo),"EcoCircular - Reporte ambiental", "Generado (UTC): "+DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm"),
            "Período: "+Value(data,"desde").Split('T')[0]+" a "+Value(data,"hasta").Split('T')[0],""};
        if(data.TryGetProperty("general",out var general))
        {
            lines.Add("RESUMEN");lines.Add("Movimientos: "+Value(general,"totalMovimientos"));
            lines.Add("Kilogramos recuperados: "+Value(general,"totalKg"));
        }
        if(data.TryGetProperty("estimaciones",out var est))
        {
            lines.Add("CO2e evitado estimado (kg): "+Value(est,"co2eEstimadoKg"));
            lines.Add("Movimientos con factor: "+Value(est,"movimientosConFactor"));
        }
        if(data.TryGetProperty("categorias",out var cats) && cats.ValueKind==JsonValueKind.Array)
        {
            lines.Add("");lines.Add("DESGLOSE POR CATEGORIA");
            foreach(var x in cats.EnumerateArray())lines.Add(Value(x,"categoria")+" - "+Value(x,"kilogramos")+" kg - "+Value(x,"movimientos")+" movimientos");
        }
        if(data.TryGetProperty("meses",out var meses) && meses.ValueKind==JsonValueKind.Array)
        {
            lines.Add("");lines.Add("EVOLUCION MENSUAL");
            foreach(var x in meses.EnumerateArray())lines.Add(Value(x,"mes")+"/"+Value(x,"anio")+": "+Value(x,"kilogramos")+" kg");
        }
        lines.Add("");lines.Add("Los factores ambientales son estimaciones, sujetos a su vigencia y fuente.");
        // A4: 595 x 842 pt, Helvetica WinAnsi. 53 líneas/página y pies.
        const int perPage=50;
        var pages=lines.Chunk(perPage).ToArray();
        var objects=new List<byte[]>();
        void Add(string data)=>objects.Add(Encoding.Latin1.GetBytes(data));
        Add("<< /Type /Catalog /Pages 2 0 R >>");
        var kids=string.Join(" ",Enumerable.Range(0,pages.Length).Select(i=>$"{3+i*2} 0 R"));
        Add($"<< /Type /Pages /Kids [{kids}] /Count {pages.Length} >>");
        for(var i=0;i<pages.Length;i++)
        {
            var content=new StringBuilder();var y=794;
            foreach(var line in pages[i])
            {
                var cropped=line.Length>98?line[..95]+"...":line;
                content.Append("BT /F1 10 Tf 42 ").Append(y).Append(" Td (").Append(Escape(cropped)).Append(") Tj ET\n");y-=15;
            }
            content.Append($"BT /F1 9 Tf 42 30 Td (EcoCircular - pagina {i+1}/{pages.Length}) Tj ET\n");
            var bytes=Encoding.Latin1.GetBytes(content.ToString());
            Add($"<< /Type /Page /Parent 2 0 R /MediaBox [0 0 595 842] /Resources << /Font << /F1 {3+pages.Length*2} 0 R >> >> /Contents {4+i*2} 0 R >>");
            var prefix=Encoding.ASCII.GetBytes($"<< /Length {bytes.Length} >>\nstream\n");
            var suffix=Encoding.ASCII.GetBytes("\nendstream");
            objects.Add(prefix.Concat(bytes).Concat(suffix).ToArray());
        }
        Add("<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica /Encoding /WinAnsiEncoding >>");
        using var output=new MemoryStream();
        void Write(string s){var b=Encoding.ASCII.GetBytes(s);output.Write(b,0,b.Length);}
        Write("%PDF-1.4\n");var offsets=new List<long>{0};
        for(var i=0;i<objects.Count;i++)
        {
            offsets.Add(output.Position);Write($"{i+1} 0 obj\n");output.Write(objects[i]);Write("\nendobj\n");
        }
        var xref=output.Position;Write($"xref\n0 {objects.Count+1}\n0000000000 65535 f \n");
        foreach(var pos in offsets.Skip(1))Write($"{pos:D10} 00000 n \n");
        Write($"trailer\n<< /Size {objects.Count+1} /Root 1 0 R >>\nstartxref\n{xref}\n%%EOF");
        return output.ToArray();
    }
}
