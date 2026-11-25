using Microsoft.Data.SqlClient;
using EcoCircular.Web.Models.Backend;
namespace EcoCircular.Web.Services.Backend;
public sealed class ImpactoService
{
 private readonly SqlStore _db;private readonly string _cadena;
 public ImpactoService(SqlStore db,IConfiguration cfg){_db=db;_cadena=cfg.GetConnectionString("EcoCircularConnection")!;}
 static SqlParameter[] P(params (string,object?)[] a)=>a.Select(x=>SqlStore.P(x.Item1,x.Item2)).ToArray();
 static Dictionary<string,object?> Map(SqlDataReader r){var d=new Dictionary<string,object?>();for(int i=0;i<r.FieldCount;i++){var name=r.GetName(i); var key=char.ToLowerInvariant(name[0])+name.Substring(1);d[key]=r.IsDBNull(i)?null:r.GetValue(i);}return d;}
 public async Task<object> Resumen(DateTime? desde,DateTime? hasta,int? centro,int? coop,CancellationToken ct,int? categoria=null,int? material=null){
    var start=(desde??DateTime.UtcNow.AddYears(-1)).Date;var end=(hasta??DateTime.UtcNow).Date.AddDays(1);
    if(start>=end)throw new ArgumentException("El rango de fechas no es válido.");
    if(centro is < 1 || categoria is < 1 || material is < 1)
        throw new ArgumentException("Los filtros seleccionados no son válidos.");
    var p=P(("@from",start),("@to",end),("@centro",centro),("@co",coop),("@categoria",categoria),("@material",material));
    const string filtro=" FROM dbo.MovimientosReciclaje mv LEFT JOIN dbo.CentrosAcopio ce ON ce.IdCentro=mv.IdCentro JOIN dbo.Materiales m ON m.IdMaterial=mv.IdMaterial JOIN dbo.CategoriasMaterial cat ON cat.IdCategoria=m.IdCategoria WHERE mv.FechaMovimiento>=@from AND mv.FechaMovimiento<@to AND (@centro IS NULL OR mv.IdCentro=@centro) AND (@co IS NULL OR ce.IdCooperativa=@co) AND (@categoria IS NULL OR m.IdCategoria=@categoria) AND (@material IS NULL OR mv.IdMaterial=@material) ";
    var general=await _db.QueryOneAsync("SELECT COUNT(*) TotalMovimientos,COALESCE(SUM(mv.PesoKg),0) TotalKg"+filtro,Map,p,ct);
    var categorias=await _db.QueryAsync("SELECT cat.Nombre Categoria,SUM(mv.PesoKg) Kilogramos,COUNT(*) Movimientos"+filtro+" GROUP BY cat.Nombre ORDER BY Kilogramos DESC",Map,p,ct);
    var meses=await _db.QueryAsync("SELECT YEAR(mv.FechaMovimiento) Anio,MONTH(mv.FechaMovimiento) Mes,SUM(mv.PesoKg) Kilogramos"+filtro+" GROUP BY YEAR(mv.FechaMovimiento),MONTH(mv.FechaMovimiento) ORDER BY Anio,Mes",Map,p,ct);
    var origenes=await _db.QueryAsync("SELECT mv.Origen,SUM(mv.PesoKg) Kilogramos"+filtro+" GROUP BY mv.Origen ORDER BY Kilogramos DESC",Map,p,ct);
    var centros=await _db.QueryAsync("SELECT ce.Nombre Centro,SUM(mv.PesoKg) Kilogramos"+filtro+" AND ce.IdCentro IS NOT NULL GROUP BY ce.Nombre ORDER BY Kilogramos DESC",Map,p,ct);
    var estimaciones=await _db.QueryOneAsync(@"SELECT SUM(CASE WHEN fac.IdFactor IS NOT NULL THEN mv.PesoKg*fac.KgCO2eEvitadosPorKg ELSE NULL END) CO2eEstimadoKg,COUNT(fac.IdFactor) MovimientosConFactor FROM dbo.MovimientosReciclaje mv LEFT JOIN dbo.CentrosAcopio ce ON ce.IdCentro=mv.IdCentro JOIN dbo.Materiales m ON m.IdMaterial=mv.IdMaterial OUTER APPLY (SELECT TOP 1 IdFactor,KgCO2eEvitadosPorKg FROM dbo.FactoresImpacto f WHERE f.IdMaterial=mv.IdMaterial AND f.FechaInicioVigencia<=CONVERT(date,mv.FechaMovimiento) AND (f.FechaFinVigencia IS NULL OR f.FechaFinVigencia>=CONVERT(date,mv.FechaMovimiento)) ORDER BY f.FechaInicioVigencia DESC) fac WHERE mv.FechaMovimiento>=@from AND mv.FechaMovimiento<@to AND (@centro IS NULL OR mv.IdCentro=@centro) AND (@co IS NULL OR ce.IdCooperativa=@co) AND (@categoria IS NULL OR m.IdCategoria=@categoria) AND (@material IS NULL OR mv.IdMaterial=@material)",Map,p,ct);
    return new {general,categorias,meses,origenes,centros,estimaciones,desde=start,hasta=end.AddDays(-1)};
 }
 public Task<List<Dictionary<string,object?>>> Factores(CancellationToken ct)=>_db.QueryAsync("SELECT f.*,m.Nombre Material FROM dbo.FactoresImpacto f JOIN dbo.Materiales m ON m.IdMaterial=f.IdMaterial ORDER BY f.FechaInicioVigencia DESC",Map,ct:ct);
 // Evita factores con períodos superpuestos para un mismo material, incluso con altas concurrentes.
 public async Task<bool> GuardarFactor(FactorGuardar f,CancellationToken ct)
 {
  if(f.IdMaterial<1 || f.KgCO2eEvitadosPorKg<0 || string.IsNullOrWhiteSpace(f.Fuente) ||
     (f.FechaFinVigencia!=null && f.FechaFinVigencia.Value.Date<f.FechaInicioVigencia.Date))return false;
  await using var c=new SqlConnection(_cadena);await c.OpenAsync(ct);
  await using var tx=await c.BeginTransactionAsync(System.Data.IsolationLevel.Serializable,ct);
  try
  {
   await using(var check=new SqlCommand(@"SELECT COUNT(*) FROM dbo.FactoresImpacto WITH(UPDLOCK,HOLDLOCK)
       WHERE IdMaterial=@m AND FechaInicioVigencia<=ISNULL(@fin,CONVERT(date,'99991231'))
         AND ISNULL(FechaFinVigencia,CONVERT(date,'99991231'))>=@ini",c,(SqlTransaction)tx))
   {
    check.Parameters.AddRange(P(("@m",f.IdMaterial),("@ini",f.FechaInicioVigencia.Date),("@fin",f.FechaFinVigencia?.Date)));
    if(Convert.ToInt32(await check.ExecuteScalarAsync(ct))!=0){await tx.RollbackAsync(ct);return false;}
   }
   await using(var insert=new SqlCommand(@"INSERT dbo.FactoresImpacto(IdMaterial,KgCO2eEvitadosPorKg,Fuente,FechaInicioVigencia,FechaFinVigencia)
       VALUES(@m,@kg,@f,@ini,@fin)",c,(SqlTransaction)tx))
   {
    insert.Parameters.AddRange(P(("@m",f.IdMaterial),("@kg",f.KgCO2eEvitadosPorKg),("@f",f.Fuente.Trim()),("@ini",f.FechaInicioVigencia.Date),("@fin",f.FechaFinVigencia?.Date)));
    await insert.ExecuteNonQueryAsync(ct);
   }
   await tx.CommitAsync(ct);return true;
  }catch{await tx.RollbackAsync(CancellationToken.None);throw;}
 }
 // Edición de vigencia. La consulta serializable evita solapamiento incluso si dos administradores editan a la vez.
 public async Task<bool> EditarFactor(int id,FactorGuardar f,CancellationToken ct)
 {
  if(id<=0 || f.IdMaterial<1 || f.KgCO2eEvitadosPorKg<0 || string.IsNullOrWhiteSpace(f.Fuente) ||
     (f.FechaFinVigencia!=null && f.FechaFinVigencia.Value.Date<f.FechaInicioVigencia.Date))return false;
  await using var c=new SqlConnection(_cadena);await c.OpenAsync(ct);
  await using var tx=await c.BeginTransactionAsync(System.Data.IsolationLevel.Serializable,ct);
  try
  {
   await using(var check=new SqlCommand(@"SELECT COUNT(*) FROM dbo.FactoresImpacto WITH(UPDLOCK,HOLDLOCK)
       WHERE IdMaterial=@m AND IdFactor<>@id AND FechaInicioVigencia<=ISNULL(@fin,CONVERT(date,'99991231'))
         AND ISNULL(FechaFinVigencia,CONVERT(date,'99991231'))>=@ini",c,(SqlTransaction)tx))
   {
    check.Parameters.AddRange(P(("@id",id),("@m",f.IdMaterial),("@ini",f.FechaInicioVigencia.Date),("@fin",f.FechaFinVigencia?.Date)));
    if(Convert.ToInt32(await check.ExecuteScalarAsync(ct))!=0){await tx.RollbackAsync(ct);return false;}
   }
   int modified;
   await using(var cmd=new SqlCommand(@"UPDATE dbo.FactoresImpacto SET IdMaterial=@m,KgCO2eEvitadosPorKg=@kg,
       Fuente=@f,FechaInicioVigencia=@ini,FechaFinVigencia=@fin WHERE IdFactor=@id",c,(SqlTransaction)tx))
   {
    cmd.Parameters.AddRange(P(("@id",id),("@m",f.IdMaterial),("@kg",f.KgCO2eEvitadosPorKg),("@f",f.Fuente.Trim()),("@ini",f.FechaInicioVigencia.Date),("@fin",f.FechaFinVigencia?.Date)));
    modified=await cmd.ExecuteNonQueryAsync(ct);
   }
   await tx.CommitAsync(ct);return modified==1;
  }catch{await tx.RollbackAsync(CancellationToken.None);throw;}
 }
 public Task<List<Dictionary<string,object?>>> Auditoria(CancellationToken ct)=>_db.QueryAsync("SELECT TOP (200) a.*,u.Correo FROM dbo.Auditoria a LEFT JOIN dbo.Usuarios u ON a.IdUsuario=u.IdUsuario ORDER BY a.Fecha DESC",Map,ct:ct);
 public Task<List<Dictionary<string,object?>>> Errores(CancellationToken ct)=>_db.QueryAsync("SELECT TOP (100) IdError,IdUsuario,Modulo,Mensaje,Fecha FROM dbo.BitacoraErrores ORDER BY Fecha DESC",Map,ct:ct);
 public Task<List<Dictionary<string,object?>>> Movimientos(int? coop,CancellationToken ct)=>_db.QueryAsync(@"SELECT TOP (500) mv.IdMovimiento,m.Nombre Material,ce.Nombre Centro,mv.PesoKg,mv.Origen,mv.FechaMovimiento,mv.Observaciones FROM dbo.MovimientosReciclaje mv JOIN dbo.Materiales m ON m.IdMaterial=mv.IdMaterial LEFT JOIN dbo.CentrosAcopio ce ON ce.IdCentro=mv.IdCentro WHERE (@co IS NULL OR ce.IdCooperativa=@co) ORDER BY mv.FechaMovimiento DESC",Map,P(("@co",coop)),ct);
}
