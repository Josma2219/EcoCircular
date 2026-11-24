using System.Globalization;
using System.IO.Compression;
using System.Text;
using System.Text.Json;

namespace EcoCircular.Web.Services.Backend;

// Reporte ambiental en PDF, sin paquetes NuGet adicionales.
// Usa los colores, las fuentes (Figtree y Bricolage Grotesque) y el logo del sitio.
// Los datos vienen del resumen filtrado en SQL Server (ImpactoService.Resumen), no del navegador.
// Si falta alguna fuente o el logo, el reporte se genera igual con Helvetica y sin logo.
public static class PdfInformeService
{
    private static string? _webRoot;

    /// <summary>Indica la carpeta wwwroot, donde están las fuentes y el logo del reporte. Se llama una vez en Program.cs.</summary>
    public static void Configurar(string? webRootPath) => _webRoot = webRootPath;

    private static string Recurso(params string[] partes)
    {
        var raiz = _webRoot ?? Path.Combine(Directory.GetCurrentDirectory(), "wwwroot");
        return Path.Combine(new[] { raiz }.Concat(partes).ToArray());
    }

    // ---------- Paleta del sitio ----------
    private static readonly Rgb Bosque = new(0x1E, 0x56, 0x31), BosqueMedio = new(0x2C, 0x6B, 0x3A), Hoja = new(0x4E, 0x9A, 0x2B),
        Hoja50 = new(0xEA, 0xF4, 0xE1), Azul = new(0x14, 0x27, 0x5A), AzulClaro = new(0x3D, 0x7F, 0xC1), Rojo = new(0xCE, 0x2B, 0x37),
        Texto = new(0x24, 0x32, 0x4A), Suave = new(0x5B, 0x68, 0x78), Gris = new(0x8A, 0x94, 0xA6), Linea = new(0xDC, 0xE4, 0xD8),
        LineaFria = new(0xE4, 0xE9, 0xEF), Neblina = new(0xF3, 0xF6, 0xF1), Canvas = new(0xF2, 0xF5, 0xF8), Cabecera = new(0xF1, 0xF5, 0xEE),
        Fila = new(0xEE, 0xF1, 0xEC), Blanco = new(0xFF, 0xFF, 0xFF), Menta = new(0xCF, 0xE6, 0xC3), Bruma = new(0xD9, 0xE6, 0xEE),
        TextoVerde = new(0x33, 0x50, 0x2F), Cafe = new(0xB8, 0x8A, 0x4E), Morado = new(0x90, 0x57, 0xA3);
    private static readonly Rgb[] ColoresCategoria = { Bosque, Azul, Hoja, AzulClaro, Cafe, Morado, Gris, Rojo };

    private static readonly CultureInfo CR = CultureInfo.GetCultureInfo("es-CR");
    private static readonly string[] MesCorto = { "Ene", "Feb", "Mar", "Abr", "May", "Jun", "Jul", "Ago", "Set", "Oct", "Nov", "Dic" };
    private static readonly string[] MesLargo = { "enero", "febrero", "marzo", "abril", "mayo", "junio", "julio", "agosto", "setiembre", "octubre", "noviembre", "diciembre" };

    private const float AnchoPagina = 595.28f, AltoPagina = 841.89f, Margen = 42f;
    private const float AnchoUtil = AnchoPagina - 2 * Margen;

    // ---------- Lectura del resumen ----------
    private static JsonElement? Prop(JsonElement o, string nombre)
    {
        if (o.ValueKind != JsonValueKind.Object) return null;
        // Las claves de los diccionarios vienen del nombre de la columna SQL; se comparan sin distinguir mayúsculas.
        foreach (var p in o.EnumerateObject())
            if (string.Equals(p.Name, nombre, StringComparison.OrdinalIgnoreCase))
                return p.Value.ValueKind is JsonValueKind.Null or JsonValueKind.Undefined ? null : p.Value;
        return null;
    }
    private static decimal? Num(JsonElement o, string nombre)
    {
        var v = Prop(o, nombre);
        if (v is null) return null;
        if (v.Value.ValueKind == JsonValueKind.Number && v.Value.TryGetDecimal(out var n)) return n;
        if (v.Value.ValueKind == JsonValueKind.String && decimal.TryParse(v.Value.GetString(), NumberStyles.Any, CultureInfo.InvariantCulture, out n)) return n;
        return null;
    }
    private static string Str(JsonElement o, string nombre) => Prop(o, nombre)?.ToString() ?? "";
    private static DateTime? Fecha(JsonElement o, string nombre) =>
        Prop(o, nombre) is { ValueKind: JsonValueKind.String } v && v.TryGetDateTime(out var d) ? d : null;
    private static IEnumerable<JsonElement> Lista(JsonElement o, string nombre) =>
        Prop(o, nombre) is { ValueKind: JsonValueKind.Array } v ? v.EnumerateArray().ToList() : Enumerable.Empty<JsonElement>();

    private static string Kg(decimal n) => n.ToString(n == Math.Round(n) ? "#,##0" : "#,##0.##", CR);
    private static string Entero(decimal n) => Math.Round(n).ToString("#,##0", CR);
    private static string Pct(decimal n) => n.ToString("0.#", CR) + " %";
    private static string FechaCorta(DateTime d) => $"{d.Day} {MesCorto[d.Month - 1].ToLowerInvariant()} {d.Year}";

    private sealed record Categoria(string Nombre, decimal Kg, decimal Movimientos);
    private sealed record Mes(int Anio, int Numero, decimal Kg);

    public static byte[] Crear(object resumen, string titulo)
    {
        var data = JsonSerializer.SerializeToElement(resumen, new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase });
        var general = Prop(data, "general") ?? default;
        var est = Prop(data, "estimaciones") ?? default;
        var desde = Fecha(data, "desde") ?? DateTime.UtcNow.AddYears(-1);
        var hasta = Fecha(data, "hasta") ?? DateTime.UtcNow;
        var totalKg = Num(general, "totalKg") ?? 0;
        var totalMov = Num(general, "totalMovimientos") ?? 0;
        var co2 = Num(est, "co2eEstimadoKg");
        var conFactor = Num(est, "movimientosConFactor") ?? 0;
        var categorias = Lista(data, "categorias").Select(x => new Categoria(Str(x, "categoria"), Num(x, "kilogramos") ?? 0, Num(x, "movimientos") ?? 0))
            .OrderByDescending(x => x.Kg).ToList();
        var porMes = Lista(data, "meses").ToDictionary(x => ((int)(Num(x, "anio") ?? 0), (int)(Num(x, "mes") ?? 0)), x => Num(x, "kilogramos") ?? 0);

        // Todos los meses del período, incluidos los que no tienen registros, para que se vean los huecos.
        var meses = new List<Mes>();
        for (var m = new DateTime(desde.Year, desde.Month, 1); m <= hasta; m = m.AddMonths(1))
            meses.Add(new Mes(m.Year, m.Month, porMes.TryGetValue((m.Year, m.Month), out var kg) ? kg : 0));
        if (meses.Count > 24) meses = meses.Where(x => x.Kg > 0).TakeLast(24).ToList();

        var esCooperativa = titulo.Contains("cooperativa", StringComparison.OrdinalIgnoreCase);
        var generado = DateTime.UtcNow.AddHours(-6); // Costa Rica no usa horario de verano (UTC-6).

        var pdf = new Pdf(Recurso("fonts", "reporte"), Recurso("images", "reporte", "logo-reporte.jpg"));
        var p = pdf.NuevaPagina();
        float y = Encabezado(pdf, p, titulo, desde, hasta, generado, esCooperativa);

        // ---- Resumen principal ----
        y += 18;
        float altoHero = 112, anchoGrande = 282, gap = 14, xDer = Margen + anchoGrande + gap, anchoDer = AnchoUtil - anchoGrande - gap;
        p.RoundRect(Margen, y, anchoGrande, altoHero, 14, Hoja50);
        var numero = Kg(totalKg);
        p.Texto(Margen + 20, y + 58, numero, pdf.Display, 44, Bosque);
        p.Texto(Margen + 20 + pdf.Display.Ancho(numero, 44) + 4, y + 58, "kg", pdf.Display, 20, Bosque);
        p.Parrafo(Margen + 20, y + 80, anchoGrande - 40, new[] { new Tramo("de material recuperado y devuelto al ciclo en el período, en lugar de terminar en el relleno sanitario.", pdf.Regular) }, 9.8f, 13.5f, TextoVerde);

        float anchoMini = (anchoDer - 10) / 2, altoMini = 56;
        Mini(pdf, p, xDer, y, anchoMini, altoMini, Entero(totalMov), totalMov == 1 ? "movimiento registrado" : "movimientos registrados");
        Mini(pdf, p, xDer + anchoMini + 10, y, anchoMini, altoMini, Entero(categorias.Count), categorias.Count == 1 ? "categoría de material" : "categorías de material");
        float yCo2 = y + altoMini + 10, altoCo2 = altoHero - altoMini - 10;
        p.RoundRect(xDer, yCo2, anchoDer, altoCo2, 12, Canvas);
        float xc = xDer + 14;
        xc = p.Texto(xc, yCo2 + 18, "CO", pdf.Regular, 8.8f, Suave);
        xc = p.Texto(xc, yCo2 + 20.5f, "2", pdf.Regular, 6.2f, Suave);
        p.Texto(xc, yCo2 + 18, "e evitado estimado", pdf.Regular, 8.8f, Suave);
        if (co2 is > 0 && conFactor > 0) p.Texto(xDer + 14, yCo2 + 38, Kg(Math.Round(co2.Value, 2)) + " kg", pdf.Display, 16, Azul);
        else p.Texto(xDer + 14, yCo2 + 37, "Sin factores vigentes", pdf.SemiBold, 10.5f, Gris);
        var detalle = totalMov > 0 ? $"{Entero(conFactor)} de {Entero(totalMov)} movimientos" : "Sin movimientos";
        p.TextoDerecha(xDer + anchoDer - 14, yCo2 + 18, detalle, pdf.Regular, 8.3f, Suave);
        p.TextoDerecha(xDer + anchoDer - 14, yCo2 + 29, "con factor vigente", pdf.Regular, 8.3f, Suave);
        y += altoHero;

        // ---- Lo más importante ----
        var claves = Conclusiones(pdf, totalKg, categorias, meses);
        y = TituloSeccion(pdf, p, y + 20, "Lo más importante");
        float altoClaves = 14;
        foreach (var c in claves) altoClaves += p.MedirParrafo(AnchoUtil - 44, c, 9.8f, 14.2f) + 4;
        altoClaves += 6;
        p.RoundRect(Margen, y, AnchoUtil, altoClaves, 12, Neblina);
        p.Rect(Margen, y, 3.5f, altoClaves, Hoja);
        float yc = y + 14;
        foreach (var c in claves)
        {
            p.Circulo(Margen + 22, yc + 6.6f, 1.8f, Texto);
            yc += p.Parrafo(Margen + 32, yc + 10, AnchoUtil - 44, c, 9.8f, 14.2f, Texto) + 4;
        }
        y += altoClaves;

        // ---- Kilos por mes ----
        y = TituloSeccion(pdf, p, y + 20, "Kilos recuperados por mes");
        y = Grafico(pdf, p, y, meses) ;

        // ---- Kilos por categoría ----
        float altoTabla = 24 + Math.Max(1, Math.Min(categorias.Count, 3)) * 21 + 26;
        if (y + 20 + 22 + altoTabla > AltoPagina - 58) { p = pdf.NuevaPagina(); y = EncabezadoContinuacion(pdf, p, titulo); }
        y = TituloSeccion(pdf, p, y + 20, "Kilos por categoría");
        Tabla(pdf, ref p, ref y, titulo, categorias, totalKg, totalMov);

        // Pie de página en todas las hojas
        for (int i = 0; i < pdf.Paginas.Count; i++) Pie(pdf, pdf.Paginas[i], i + 1, pdf.Paginas.Count);
        return pdf.Construir();
    }

    // ---------- Secciones ----------
    private static float Encabezado(Pdf pdf, Pagina p, string titulo, DateTime desde, DateTime hasta, DateTime generado, bool esCooperativa)
    {
        const float alto = 118;
        p.Degradado(0, 0, AnchoPagina, alto, Bosque, BosqueMedio, Azul);
        p.Anillo(AnchoPagina - 30, -10, 92, 18, Blanco, 0.07f);
        float placa = 86;
        p.RoundRect(Margen, (alto - placa) / 2, placa, placa - 10, 16, Blanco);
        if (pdf.Logo is not null) p.Imagen(Margen + 8, (alto - placa) / 2 + 6, placa - 16, placa - 22);
        else p.Texto(Margen + 14, alto / 2 + 4, "EcoCircular", pdf.Bold, 12, Bosque);

        float x = Margen + placa + 22;
        p.Texto(x, 34, "EcoCircular · Reporte ambiental", pdf.SemiBold, 9.5f, Menta);
        p.Texto(x, 60, titulo, pdf.Display, 23, Blanco);
        var columnas = new[] { ("Período", $"{FechaCorta(desde)} al {FechaCorta(hasta)}"), ("Generado", $"{FechaCorta(generado)}, {(generado.Hour % 12 == 0 ? 12 : generado.Hour % 12)}:{generado.Minute:00} {(generado.Hour < 12 ? "a. m." : "p. m.")}"),
            ("Alcance", esCooperativa ? "Mi cooperativa" : "Todos los centros") };
        foreach (var (etiqueta, valor) in columnas)
        {
            p.Texto(x, 82, etiqueta, pdf.Regular, 8.5f, Bruma);
            p.Texto(x, 95, valor, pdf.SemiBold, 9.3f, Blanco);
            x += Math.Max(pdf.SemiBold.Ancho(valor, 9.3f), pdf.Regular.Ancho(etiqueta, 8.5f)) + 22;
        }
        Bandera(p, alto, 6);
        return alto + 6;
    }

    private static float EncabezadoContinuacion(Pdf pdf, Pagina p, string titulo)
    {
        const float alto = 46;
        p.Degradado(0, 0, AnchoPagina, alto, Bosque, BosqueMedio, Azul);
        p.Texto(Margen, 28, titulo, pdf.Display, 13, Blanco);
        p.TextoDerecha(AnchoPagina - Margen, 28, "EcoCircular · Reporte ambiental", pdf.SemiBold, 8.5f, Menta);
        Bandera(p, alto, 4);
        return alto + 4;
    }

    private static void Bandera(Pagina p, float y, float alto)
    {
        float u = alto / 6;
        p.Rect(0, y, AnchoPagina, u, Azul); p.Rect(0, y + u, AnchoPagina, u, Blanco);
        p.Rect(0, y + 2 * u, AnchoPagina, 2 * u, Rojo); p.Rect(0, y + 4 * u, AnchoPagina, u, Blanco);
        p.Rect(0, y + 5 * u, AnchoPagina, u, Azul);
    }

    private static void Mini(Pdf pdf, Pagina p, float x, float y, float w, float h, string valor, string etiqueta)
    {
        p.RoundRect(x, y, w, h, 12, Blanco, LineaFria);
        p.Texto(x + 12, y + 26, valor, pdf.Display, 18, Azul);
        p.Parrafo(x + 12, y + 42, w - 20, new[] { new Tramo(etiqueta, pdf.Regular) }, 8.3f, 10.5f, Suave);
    }

    private static float TituloSeccion(Pdf pdf, Pagina p, float y, string texto)
    {
        p.RoundRect(Margen, y - 1, 3.8f, 14, 1.9f, Bosque);
        p.Texto(Margen + 11, y + 11, texto, pdf.Display, 13, Azul);
        return y + 22;
    }

    private static List<Tramo[]> Conclusiones(Pdf pdf, decimal total, List<Categoria> categorias, List<Mes> meses)
    {
        var lista = new List<Tramo[]>();
        if (total <= 0)
        {
            lista.Add(new[] { new Tramo("No hay movimientos de reciclaje registrados en el período seleccionado.", pdf.Regular) });
            return lista;
        }
        var top = categorias.FirstOrDefault();
        if (top is not null && top.Kg > 0)
        {
            var parte = top.Kg / total * 100;
            var frase = parte >= 50 ? "aportó más de la mitad de lo recuperado" : parte >= 100m / 3 ? "aportó más de un tercio de lo recuperado"
                : parte >= 25 ? "aportó más de una cuarta parte de lo recuperado" : "fue la categoría con más kilos";
            lista.Add(new[] { new Tramo(top.Nombre, pdf.Bold), new Tramo($" {frase}: {Kg(top.Kg)} kg ({Pct(Math.Round(parte, 1))}).", pdf.Regular) });
        }
        var pico = meses.OrderByDescending(m => m.Kg).FirstOrDefault();
        if (pico is not null && pico.Kg > 0)
            lista.Add(new[] { new Tramo($"{char.ToUpper(MesLargo[pico.Numero - 1][0])}{MesLargo[pico.Numero - 1][1..]} {pico.Anio}", pdf.Bold), new Tramo($" fue el mes con más kilos: {Kg(pico.Kg)} kg.", pdf.Regular) });
        var activos = meses.Where(m => m.Kg > 0).ToList();
        var vacios = meses.Count - activos.Count;
        if (activos.Count > 0)
        {
            var promedio = Kg(Math.Round(activos.Sum(m => m.Kg) / activos.Count, 1));
            string texto;
            var hueco = HuecoMasLargo(meses);
            if (hueco is { } h && h.Item2 - h.Item1 >= 1)
                texto = $"Entre {MesLargo[meses[h.Item1].Numero - 1]} {meses[h.Item1].Anio} y {MesLargo[meses[h.Item2].Numero - 1]} {meses[h.Item2].Anio} no hubo registros. En los meses con actividad el promedio fue de {promedio} kg.";
            else if (vacios > 0)
                texto = $"Hubo {vacios} {(vacios == 1 ? "mes" : "meses")} sin registros. En los meses con actividad el promedio fue de {promedio} kg.";
            else
                texto = $"Hubo registros todos los meses, con un promedio de {promedio} kg por mes.";
            lista.Add(new[] { new Tramo(texto, pdf.Regular) });
        }
        return lista;
    }

    private static (int, int)? HuecoMasLargo(List<Mes> meses)
    {
        (int, int)? mejor = null; int inicio = -1;
        for (int i = 0; i <= meses.Count; i++)
        {
            bool vacio = i < meses.Count && meses[i].Kg == 0;
            if (vacio && inicio < 0) inicio = i;
            if (!vacio && inicio >= 0)
            {
                if (mejor is null || (i - 1 - inicio) > (mejor.Value.Item2 - mejor.Value.Item1)) mejor = (inicio, i - 1);
                inicio = -1;
            }
        }
        return mejor;
    }

    private static float Grafico(Pdf pdf, Pagina p, float y, List<Mes> meses)
    {
        const float alto = 158;
        p.RoundRect(Margen, y, AnchoUtil, alto, 12, Blanco, LineaFria);
        if (meses.Count == 0) { p.Texto(Margen + 16, y + 30, "Sin datos para el período.", pdf.Regular, 10, Suave); return y + alto; }
        float izq = Margen + 34, der = Margen + AnchoUtil - 14, arriba = y + 24, base0 = y + alto - 36;
        var max = meses.Max(m => m.Kg);
        var tope = EscalaBonita(max <= 0 ? 1 : max);
        for (int i = 0; i <= 4; i++)
        {
            var v = tope * i / 4; float gy = base0 - (base0 - arriba) * i / 4;
            p.Linea(izq, gy, der, gy, i == 0 ? Linea : new Rgb(0xED, 0xF0, 0xF4), 0.6f);
            p.TextoDerecha(izq - 6, gy + 3, Kg(v), pdf.Regular, 7.3f, Gris);
        }
        float paso = (der - izq) / meses.Count, ancho = Math.Min(paso * 0.6f, 34);
        var maxIdx = meses.FindIndex(m => m.Kg == max && max > 0);
        for (int i = 0; i < meses.Count; i++)
        {
            var m = meses[i]; float cx = izq + paso * i + paso / 2;
            if (m.Kg > 0)
            {
                float h = (float)(m.Kg / tope) * (base0 - arriba);
                p.RoundRectTop(cx - ancho / 2, base0 - h, ancho, h, Math.Min(4, ancho / 3), i == maxIdx ? Bosque : Hoja);
                p.TextoCentro(cx, base0 - h - 5, Kg(m.Kg), pdf.Bold, 7.8f, Azul);
            }
            else p.RoundRect(cx - ancho / 2, base0 - 2.2f, ancho, 2.2f, 1.1f, Linea);
            p.TextoCentro(cx, base0 + 13, MesCorto[m.Numero - 1], pdf.Regular, 7.8f, Suave);
            if (i == 0 || m.Numero == 1) p.TextoCentro(cx, base0 + 23, m.Anio.ToString(CultureInfo.InvariantCulture), pdf.SemiBold, 6.8f, Gris);
        }
        return y + alto;
    }

    private static decimal EscalaBonita(decimal max)
    {
        var bruto = (double)max / 4; var exp = Math.Pow(10, Math.Floor(Math.Log10(bruto)));
        var f = bruto / exp; var paso = (f <= 1 ? 1 : f <= 2 ? 2 : f <= 2.5 ? 2.5 : f <= 5 ? 5 : 10) * exp;
        return (decimal)(paso * 4);
    }

    private static void Tabla(Pdf pdf, ref Pagina p, ref float y, string titulo, List<Categoria> cats, decimal total, decimal totalMov)
    {
        float xNombre = Margen + 10, xKg = Margen + 210, xBarra = Margen + 228, anchoBarra = 140, xPct = Margen + 432, xMov = Margen + AnchoUtil - 10;
        void DibujarCabecera(Pagina pg, float yy)
        {
            pg.RoundRect(Margen, yy, AnchoUtil, 22, 8, Cabecera);
            pg.Texto(xNombre, yy + 14.5f, "Categoría", pdf.SemiBold, 8.3f, Suave);
            pg.TextoDerecha(xKg, yy + 14.5f, "Kilogramos", pdf.SemiBold, 8.3f, Suave);
            pg.Texto(xBarra, yy + 14.5f, "Participación", pdf.SemiBold, 8.3f, Suave);
            pg.TextoDerecha(xPct, yy + 14.5f, "%", pdf.SemiBold, 8.3f, Suave);
            pg.TextoDerecha(xMov, yy + 14.5f, "Movimientos", pdf.SemiBold, 8.3f, Suave);
        }
        DibujarCabecera(p, y); y += 26;
        if (cats.Count == 0) { p.Texto(xNombre, y + 14, "No hay categorías con movimientos en el período.", pdf.Regular, 9.5f, Suave); y += 24; }
        var maxKg = cats.Count > 0 ? cats.Max(c => c.Kg) : 0;
        for (int i = 0; i < cats.Count; i++)
        {
            if (y + 21 > AltoPagina - 58) { p = pdf.NuevaPagina(); y = EncabezadoContinuacion(pdf, p, titulo) + 20; DibujarCabecera(p, y); y += 26; }
            var c = cats[i]; var color = ColoresCategoria[i % ColoresCategoria.Length];
            p.Circulo(xNombre + 3.5f, y + 10, 3.3f, color);
            p.Texto(xNombre + 13, y + 13.5f, Recortar(pdf, c.Nombre, pdf.Regular, 9.6f, xKg - xNombre - 70), pdf.Regular, 9.6f, Texto);
            p.TextoDerecha(xKg, y + 13.5f, Kg(c.Kg) + " kg", pdf.Regular, 9.6f, Texto);
            p.RoundRect(xBarra, y + 7.5f, anchoBarra, 6, 3, Fila);
            if (c.Kg > 0 && maxKg > 0) p.RoundRect(xBarra, y + 7.5f, Math.Max(6, anchoBarra * (float)(c.Kg / maxKg)), 6, 3, color);
            p.TextoDerecha(xPct, y + 13.5f, total > 0 ? Pct(Math.Round(c.Kg / total * 100, 1)) : "0 %", pdf.Bold, 9.6f, Azul);
            p.TextoDerecha(xMov, y + 13.5f, Entero(c.Movimientos), pdf.Regular, 9.6f, Texto);
            if (i < cats.Count - 1) p.Linea(Margen, y + 21, Margen + AnchoUtil, y + 21, Fila, 0.7f);
            y += 21;
        }
        p.Linea(Margen, y + 2, Margen + AnchoUtil, y + 2, Linea, 1.4f);
        p.Texto(xNombre, y + 19, "Total", pdf.Bold, 9.8f, Texto);
        p.TextoDerecha(xKg, y + 19, Kg(total) + " kg", pdf.Bold, 9.8f, Texto);
        p.TextoDerecha(xPct, y + 19, total > 0 ? "100 %" : "0 %", pdf.Bold, 9.8f, Azul);
        p.TextoDerecha(xMov, y + 19, Entero(totalMov), pdf.Bold, 9.8f, Texto);
        y += 28;
    }

    private static string Recortar(Pdf pdf, string s, Fuente f, float tam, float max)
    {
        if (f.Ancho(s, tam) <= max) return s;
        while (s.Length > 1 && f.Ancho(s + "...", tam) > max) s = s[..^1];
        return s + "...";
    }

    private static void Pie(Pdf pdf, Pagina p, int numero, int total)
    {
        float y = AltoPagina - 46;
        var nota = new[] { new Tramo("El CO2e evitado es una estimación: solo incluye movimientos de materiales con un factor ambiental vigente en la fecha del movimiento. Fuente: movimientos de reciclaje registrados en EcoCircular.", pdf.Regular) };
        p.Parrafo(Margen, y, 380, nota, 7.6f, 10.4f, Suave);
        p.TextoDerecha(AnchoPagina - Margen, y + 10, $"Página {numero} de {total}", pdf.Regular, 8, Suave);
        Bandera(p, AltoPagina - 6, 6);
    }

    // =====================================================================
    // Motor PDF mínimo: páginas, texto con fuentes TrueType incrustadas,
    // rectángulos redondeados, degradado, transparencia e imagen JPEG.
    // =====================================================================
    private readonly record struct Rgb(byte R, byte G, byte B)
    {
        public string Fill => $"{F(R / 255f)} {F(G / 255f)} {F(B / 255f)} rg";
        public string Stroke => $"{F(R / 255f)} {F(G / 255f)} {F(B / 255f)} RG";
        public string Arr => $"[{F(R / 255f)} {F(G / 255f)} {F(B / 255f)}]";
    }
    private static string F(float v) => v.ToString("0.###", CultureInfo.InvariantCulture);
    private sealed record Tramo(string Texto, Fuente Fuente);

    private sealed class Fuente
    {
        public string Recurso = "";
        public string NombreBase = "Helvetica";
        public byte[]? Archivo;
        public int[] Anchos = new int[256];
        public int Ascent = 718, Descent = -207, CapHeight = 718, Flags = 32;
        public int[] BBox = { -166, -225, 1000, 931 };
        public int Objeto;
        public float Ancho(string s, float tam) { float w = 0; foreach (var b in Pdf.WinAnsi(s)) w += Anchos[b]; return w * tam / 1000f; }
    }

    private sealed class Pagina
    {
        public readonly StringBuilder C = new();
        public readonly Pdf Doc;
        public bool UsaTransparencia, UsaDegradado, UsaImagen;
        public Pagina(Pdf doc) => Doc = doc;
        private static float Y(float y) => AltoPagina - y;

        public void Rect(float x, float y, float w, float h, Rgb fill) => C.Append($"{fill.Fill} {F(x)} {F(Y(y + h))} {F(w)} {F(h)} re f\n");
        public void Linea(float x1, float y1, float x2, float y2, Rgb color, float grosor) =>
            C.Append($"{color.Stroke} {F(grosor)} w {F(x1)} {F(Y(y1))} m {F(x2)} {F(Y(y2))} l S\n");

        private void Redondeado(float x, float y, float w, float h, float r, bool soloArriba = false)
        {
            r = Math.Min(r, Math.Min(w, h) / 2); const float k = 0.5523f;
            float x0 = x, x1 = x + w, y0 = Y(y + h), y1 = Y(y), rb = soloArriba ? 0 : r;
            C.Append($"{F(x0 + rb)} {F(y0)} m {F(x1 - rb)} {F(y0)} l ");
            if (rb > 0) C.Append($"{F(x1 - rb + rb * k)} {F(y0)} {F(x1)} {F(y0 + rb - rb * k)} {F(x1)} {F(y0 + rb)} c ");
            C.Append($"{F(x1)} {F(y1 - r)} l {F(x1)} {F(y1 - r + r * k)} {F(x1 - r + r * k)} {F(y1)} {F(x1 - r)} {F(y1)} c ");
            C.Append($"{F(x0 + r)} {F(y1)} l {F(x0 + r - r * k)} {F(y1)} {F(x0)} {F(y1 - r + r * k)} {F(x0)} {F(y1 - r)} c ");
            C.Append($"{F(x0)} {F(y0 + rb)} l ");
            if (rb > 0) C.Append($"{F(x0)} {F(y0 + rb - rb * k)} {F(x0 + rb - rb * k)} {F(y0)} {F(x0 + rb)} {F(y0)} c ");
            C.Append("h ");
        }
        public void RoundRect(float x, float y, float w, float h, float r, Rgb fill, Rgb? borde = null)
        {
            if (w <= 0 || h <= 0) return;
            C.Append(fill.Fill).Append(' ');
            if (borde is { } b) C.Append(b.Stroke).Append(" 0.8 w ");
            Redondeado(x, y, w, h, r); C.Append(borde is null ? "f\n" : "B\n");
        }
        public void RoundRectTop(float x, float y, float w, float h, float r, Rgb fill)
        { if (w <= 0 || h <= 0) return; C.Append(fill.Fill).Append(' '); Redondeado(x, y, w, h, r, true); C.Append("f\n"); }
        public void Circulo(float cx, float cy, float r, Rgb fill) => RoundRect(cx - r, cy - r, 2 * r, 2 * r, r, fill);
        public void Anillo(float cx, float cy, float r, float grosor, Rgb color, float alfa)
        {
            UsaTransparencia = true; const float k = 0.5523f; float y = Y(cy);
            C.Append($"q /GSa gs {color.Stroke} {F(grosor)} w {F(cx + r)} {F(y)} m ");
            C.Append($"{F(cx + r)} {F(y + r * k)} {F(cx + r * k)} {F(y + r)} {F(cx)} {F(y + r)} c ");
            C.Append($"{F(cx - r * k)} {F(y + r)} {F(cx - r)} {F(y + r * k)} {F(cx - r)} {F(y)} c ");
            C.Append($"{F(cx - r)} {F(y - r * k)} {F(cx - r * k)} {F(y - r)} {F(cx)} {F(y - r)} c ");
            C.Append($"{F(cx + r * k)} {F(y - r)} {F(cx + r)} {F(y - r * k)} {F(cx + r)} {F(y)} c S Q\n");
        }
        public void Degradado(float x, float y, float w, float h, Rgb a, Rgb b, Rgb c)
        {
            UsaDegradado = true; Doc.ColoresDegradado = (a, b, c);
            C.Append($"q {F(x)} {F(Y(y + h))} {F(w)} {F(h)} re W n /ShFondo sh Q\n");
        }
        public void Imagen(float x, float y, float wMax, float hMax)
        {
            if (Doc.Logo is null) return; UsaImagen = true;
            var (iw, ih) = (Doc.Logo.Value.Ancho, Doc.Logo.Value.Alto);
            float escala = Math.Min(wMax / iw, hMax / ih), w = iw * escala, h = ih * escala;
            float ox = x + (wMax - w) / 2, oy = y + (hMax - h) / 2;
            C.Append($"q {F(w)} 0 0 {F(h)} {F(ox)} {F(Y(oy + h))} cm /Logo Do Q\n");
        }
        public float Texto(float x, float yBase, string s, Fuente f, float tam, Rgb color)
        {
            C.Append($"BT {color.Fill} /{f.Recurso} {F(tam)} Tf {F(x)} {F(Y(yBase))} Td <{Hex(s)}> Tj ET\n");
            return x + f.Ancho(s, tam);
        }
        public void TextoDerecha(float xDer, float yBase, string s, Fuente f, float tam, Rgb color) => Texto(xDer - f.Ancho(s, tam), yBase, s, f, tam, color);
        public void TextoCentro(float cx, float yBase, string s, Fuente f, float tam, Rgb color) => Texto(cx - f.Ancho(s, tam) / 2, yBase, s, f, tam, color);
        private static string Hex(string s) => Convert.ToHexString(Pdf.WinAnsi(s));

        // Ajuste de línea con tramos de distinta fuente (por ejemplo, una palabra en negrita).
        private static List<List<(string, Fuente)>> Lineas(float ancho, IEnumerable<Tramo> tramos, float tam)
        {
            var lineas = new List<List<(string, Fuente)>> { new() }; float usado = 0;
            foreach (var t in tramos)
                foreach (var palabra in System.Text.RegularExpressions.Regex.Split(t.Texto, "(?<= )"))
                {
                    if (palabra.Length == 0) continue;
                    float w = t.Fuente.Ancho(palabra, tam);
                    if (usado + t.Fuente.Ancho(palabra.TrimEnd(), tam) > ancho && usado > 0) { lineas.Add(new()); usado = 0; }
                    lineas[^1].Add((palabra, t.Fuente)); usado += w;
                }
            return lineas;
        }
        public float MedirParrafo(float ancho, IEnumerable<Tramo> tramos, float tam, float interlineado) => Lineas(ancho, tramos, tam).Count * interlineado;
        public float Parrafo(float x, float yBase, float ancho, IEnumerable<Tramo> tramos, float tam, float interlineado, Rgb color)
        {
            var lineas = Lineas(ancho, tramos, tam); float y = yBase;
            foreach (var l in lineas) { float cx = x; foreach (var (s, f) in l) cx = Texto(cx, y, s, f, tam, color); y += interlineado; }
            return lineas.Count * interlineado;
        }
    }

    private sealed class Pdf
    {
        public readonly List<Pagina> Paginas = new();
        public readonly Fuente Regular, SemiBold, Bold, Display;
        public readonly (byte[] Datos, int Ancho, int Alto)? Logo;
        public (Rgb, Rgb, Rgb) ColoresDegradado = (Bosque, BosqueMedio, Azul);

        public Pdf(string carpetaFuentes, string rutaLogo)
        {
            Regular = Cargar("F1", Path.Combine(carpetaFuentes, "Figtree-Regular.ttf"), "Helvetica");
            SemiBold = Cargar("F2", Path.Combine(carpetaFuentes, "Figtree-SemiBold.ttf"), "Helvetica-Bold");
            Bold = Cargar("F3", Path.Combine(carpetaFuentes, "Figtree-Bold.ttf"), "Helvetica-Bold");
            Display = Cargar("F4", Path.Combine(carpetaFuentes, "BricolageGrotesque-ExtraBold.ttf"), "Helvetica-Bold");
            try { if (File.Exists(rutaLogo)) { var b = File.ReadAllBytes(rutaLogo); var t = TamanoJpeg(b); if (t is { } d) Logo = (b, d.Item1, d.Item2); } }
            catch (IOException) { Logo = null; }
        }
        public Pagina NuevaPagina() { var p = new Pagina(this); Paginas.Add(p); return p; }

        // WinAnsiEncoding: Latin-1 más los caracteres especiales de 0x80 a 0x9F.
        private static readonly Dictionary<char, byte> Especiales = new()
        {
            ['€'] = 0x80, ['‚'] = 0x82, ['ƒ'] = 0x83, ['„'] = 0x84, ['…'] = 0x85, ['†'] = 0x86, ['‡'] = 0x87, ['ˆ'] = 0x88, ['‰'] = 0x89,
            ['Š'] = 0x8A, ['‹'] = 0x8B, ['Œ'] = 0x8C, ['Ž'] = 0x8E, ['‘'] = 0x91, ['’'] = 0x92, ['“'] = 0x93, ['”'] = 0x94, ['•'] = 0x95,
            ['–'] = 0x96, ['—'] = 0x97, ['˜'] = 0x98, ['™'] = 0x99, ['š'] = 0x9A, ['›'] = 0x9B, ['œ'] = 0x9C, ['ž'] = 0x9E, ['Ÿ'] = 0x9F,
        };
        public static byte[] WinAnsi(string s)
        {
            var r = new List<byte>(s.Length);
            foreach (var ch in s.Normalize(NormalizationForm.FormC))
            {
                var c = ch is ' ' or ' ' ? ' ' : ch is '₂' ? '2' : ch;
                if (Especiales.TryGetValue(c, out var b)) r.Add(b);
                else if ((c >= 32 && c < 127) || (c >= 0xA0 && c <= 0xFF)) r.Add((byte)c);
                else r.Add((byte)'?');
            }
            return r.ToArray();
        }
        private static char Unicode(int b)
        {
            foreach (var kv in Especiales) if (kv.Value == b) return kv.Key;
            return (char)b;
        }

        // Lee de la fuente TrueType solo lo necesario: métricas, anchos de 32 a 255 y caja.
        private static Fuente Cargar(string recurso, string ruta, string respaldo)
        {
            var f = new Fuente { Recurso = recurso, NombreBase = respaldo };
            try
            {
                if (!File.Exists(ruta)) throw new FileNotFoundException(ruta);
                var d = File.ReadAllBytes(ruta);
                ushort U16(int o) => (ushort)(d[o] << 8 | d[o + 1]);
                short S16(int o) => (short)U16(o);
                uint U32(int o) => (uint)(d[o] << 24 | d[o + 1] << 16 | d[o + 2] << 8 | d[o + 3]);
                var tablas = new Dictionary<string, int>();
                int n = U16(4);
                for (int i = 0; i < n; i++) { int o = 12 + i * 16; tablas[Encoding.ASCII.GetString(d, o, 4)] = (int)U32(o + 8); }
                int head = tablas["head"], hhea = tablas["hhea"], hmtx = tablas["hmtx"], cmap = tablas["cmap"];
                float upm = U16(head + 18), esc = 1000f / upm;
                f.BBox = new[] { (int)(S16(head + 36) * esc), (int)(S16(head + 38) * esc), (int)(S16(head + 40) * esc), (int)(S16(head + 42) * esc) };
                f.Ascent = (int)(S16(hhea + 4) * esc); f.Descent = (int)(S16(hhea + 6) * esc);
                f.CapHeight = tablas.TryGetValue("OS/2", out var os2) && U16(os2) >= 2 ? (int)(S16(os2 + 88) * esc) : f.Ascent;
                int nMetrics = U16(hhea + 34);
                // Subtabla de cmap con formato 4 (Unicode BMP).
                int sub = -1;
                for (int i = 0; i < U16(cmap + 2); i++)
                {
                    int rec = cmap + 4 + i * 8, off = cmap + (int)U32(rec + 4);
                    if (U16(off) == 4 && (U16(rec) == 3 || U16(rec) == 0)) { sub = off; break; }
                }
                if (sub < 0) throw new InvalidDataException("cmap");
                int segX2 = U16(sub + 6), ends = sub + 14, starts = ends + segX2 + 2, deltas = starts + segX2, rangos = deltas + segX2;
                int Glifo(int cp)
                {
                    for (int s = 0; s < segX2 / 2; s++)
                    {
                        int fin = U16(ends + s * 2), ini = U16(starts + s * 2);
                        if (cp > fin) continue; if (cp < ini) return 0;
                        int delta = S16(deltas + s * 2), ro = U16(rangos + s * 2);
                        if (ro == 0) return (cp + delta) & 0xFFFF;
                        int g = U16(rangos + s * 2 + ro + (cp - ini) * 2);
                        return g == 0 ? 0 : (g + delta) & 0xFFFF;
                    }
                    return 0;
                }
                int AnchoGlifo(int g) => U16(hmtx + 4 * Math.Min(g, nMetrics - 1));
                for (int b = 32; b < 256; b++) f.Anchos[b] = (int)Math.Round(AnchoGlifo(Glifo(Unicode(b))) * esc);
                f.Anchos[0xA0] = f.Anchos[32];
                f.Archivo = d;
                f.NombreBase = Path.GetFileNameWithoutExtension(ruta).Replace(" ", "");
                f.Flags = 32;
            }
            catch (Exception e) when (e is IOException or InvalidDataException or KeyNotFoundException or IndexOutOfRangeException)
            {
                // Respaldo: métricas aproximadas de Helvetica para no romper el reporte.
                f.Archivo = null;
                for (int b = 32; b < 256; b++) f.Anchos[b] = respaldo.EndsWith("Bold") ? 580 : 540;
            }
            return f;
        }

        private static (int, int)? TamanoJpeg(byte[] b)
        {
            int i = 2;
            while (i + 9 < b.Length)
            {
                if (b[i] != 0xFF) return null;
                int marca = b[i + 1], largo = b[i + 2] << 8 | b[i + 3];
                if (marca is >= 0xC0 and <= 0xC3) return (b[i + 7] << 8 | b[i + 8], b[i + 5] << 8 | b[i + 6]);
                i += 2 + largo;
            }
            return null;
        }

        private static byte[] Comprimir(byte[] datos)
        {
            using var ms = new MemoryStream();
            using (var z = new ZLibStream(ms, CompressionLevel.Optimal, true)) z.Write(datos);
            return ms.ToArray();
        }

        public byte[] Construir()
        {
            var objetos = new List<byte[]>();
            int Reservar() { objetos.Add(Array.Empty<byte>()); return objetos.Count; }
            void Poner(int id, string s) => objetos[id - 1] = Encoding.Latin1.GetBytes(s);
            void PonerStream(int id, string dic, byte[] datos)
            {
                var cab = Encoding.ASCII.GetBytes($"<< {dic} /Length {datos.Length} >>\nstream\n");
                objetos[id - 1] = cab.Concat(datos).Concat(Encoding.ASCII.GetBytes("\nendstream")).ToArray();
            }

            int catalogo = Reservar(), paginas = Reservar();
            var fuentes = new[] { Regular, SemiBold, Bold, Display };
            foreach (var f in fuentes)
            {
                f.Objeto = Reservar();
                var anchos = string.Join(" ", f.Anchos.Skip(32).Take(224));
                if (f.Archivo is null)
                {
                    Poner(f.Objeto, $"<< /Type /Font /Subtype /Type1 /BaseFont /{f.NombreBase} /Encoding /WinAnsiEncoding >>");
                    continue;
                }
                int desc = Reservar(), archivo = Reservar();
                var comp = Comprimir(f.Archivo);
                PonerStream(archivo, $"/Filter /FlateDecode /Length1 {f.Archivo.Length}", comp);
                Poner(desc, $"<< /Type /FontDescriptor /FontName /{f.NombreBase} /Flags {f.Flags} /FontBBox [{string.Join(" ", f.BBox)}] /ItalicAngle 0 " +
                            $"/Ascent {f.Ascent} /Descent {f.Descent} /CapHeight {f.CapHeight} /StemV 80 /FontFile2 {archivo} 0 R >>");
                Poner(f.Objeto, $"<< /Type /Font /Subtype /TrueType /BaseFont /{f.NombreBase} /FirstChar 32 /LastChar 255 /Widths [{anchos}] " +
                                $"/Encoding /WinAnsiEncoding /FontDescriptor {desc} 0 R >>");
            }
            int logo = 0;
            if (Logo is { } l)
            {
                logo = Reservar();
                PonerStream(logo, $"/Type /XObject /Subtype /Image /Width {l.Ancho} /Height {l.Alto} /ColorSpace /DeviceRGB /BitsPerComponent 8 /Filter /DCTDecode", l.Datos);
            }
            int gs = Reservar(); Poner(gs, "<< /Type /ExtGState /CA 0.07 /ca 0.07 >>");
            var (a, b, c) = ColoresDegradado;
            int sombra = Reservar();
            Poner(sombra, $"<< /ShadingType 2 /ColorSpace /DeviceRGB /Coords [0 0 {F(AnchoPagina)} 0] /Extend [true true] /Function << /FunctionType 3 /Domain [0 1] " +
                          $"/Functions [<< /FunctionType 2 /Domain [0 1] /C0 {a.Arr} /C1 {b.Arr} /N 1 >> << /FunctionType 2 /Domain [0 1] /C0 {b.Arr} /C1 {c.Arr} /N 1 >>] " +
                          "/Bounds [0.45] /Encode [0 1 0 1] >> >>");

            var fuentesDic = string.Join(" ", fuentes.Select(f => $"/{f.Recurso} {f.Objeto} 0 R"));
            var hijos = new List<int>();
            foreach (var p in Paginas)
            {
                int pagina = Reservar(), contenido = Reservar(); hijos.Add(pagina);
                PonerStream(contenido, "/Filter /FlateDecode", Comprimir(Encoding.ASCII.GetBytes(p.C.ToString())));
                var recursos = $"/Font << {fuentesDic} >> /ExtGState << /GSa {gs} 0 R >> /Shading << /ShFondo {sombra} 0 R >>" + (logo > 0 ? $" /XObject << /Logo {logo} 0 R >>" : "");
                Poner(pagina, $"<< /Type /Page /Parent {paginas} 0 R /MediaBox [0 0 {F(AnchoPagina)} {F(AltoPagina)}] /Resources << {recursos} >> /Contents {contenido} 0 R >>");
            }
            Poner(paginas, $"<< /Type /Pages /Kids [{string.Join(" ", hijos.Select(h => $"{h} 0 R"))}] /Count {hijos.Count} >>");
            Poner(catalogo, $"<< /Type /Catalog /Pages {paginas} 0 R /Lang (es-CR) >>");

            using var salida = new MemoryStream();
            void W(string s) { var x = Encoding.ASCII.GetBytes(s); salida.Write(x, 0, x.Length); }
            W("%PDF-1.4\n");
            var posiciones = new List<long>();
            for (int i = 0; i < objetos.Count; i++) { posiciones.Add(salida.Position); W($"{i + 1} 0 obj\n"); salida.Write(objetos[i]); W("\nendobj\n"); }
            var xref = salida.Position;
            W($"xref\n0 {objetos.Count + 1}\n0000000000 65535 f \n");
            foreach (var pos in posiciones) W($"{pos:D10} 00000 n \n");
            W($"trailer\n<< /Size {objetos.Count + 1} /Root {catalogo} 0 R >>\nstartxref\n{xref}\n%%EOF");
            return salida.ToArray();
        }
    }
}
