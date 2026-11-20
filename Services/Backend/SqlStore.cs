using System.Data;
using Microsoft.Data.SqlClient;

namespace EcoCircular.Web.Services.Backend;

// Usamos SQL parametrizado sobre la misma conexión EcoCircularG5; sin depender
// de los nombres que Database First asigne a las entidades del proyecto.
public sealed class SqlStore
{
    private readonly string _cadena;
    public SqlStore(IConfiguration configuration)
    {
        _cadena = configuration.GetConnectionString("EcoCircularConnection")
            ?? throw new InvalidOperationException("Falta la cadena EcoCircularConnection.");
    }

    public async Task<T> QueryOneAsync<T>(string sql, Func<SqlDataReader, T> map,
        IEnumerable<SqlParameter>? parametros = null, CancellationToken ct = default)
    {
        await using var c = new SqlConnection(_cadena);
        await c.OpenAsync(ct);
        await using var cmd = new SqlCommand(sql, c);
        if (parametros != null) cmd.Parameters.AddRange(CopiarParametros(parametros));
        await using var reader = await cmd.ExecuteReaderAsync(CommandBehavior.SingleRow, ct);
        return await reader.ReadAsync(ct) ? map(reader) : default!;
    }

    public async Task<List<T>> QueryAsync<T>(string sql, Func<SqlDataReader, T> map,
        IEnumerable<SqlParameter>? parametros = null, CancellationToken ct = default)
    {
        var result = new List<T>();
        await using var c = new SqlConnection(_cadena);
        await c.OpenAsync(ct);
        await using var cmd = new SqlCommand(sql, c);
        if (parametros != null) cmd.Parameters.AddRange(CopiarParametros(parametros));
        await using var reader = await cmd.ExecuteReaderAsync(ct);
        while (await reader.ReadAsync(ct)) result.Add(map(reader));
        return result;
    }

    public async Task<int> ExecuteAsync(string sql, IEnumerable<SqlParameter>? parametros = null, CancellationToken ct = default)
    {
        await using var c = new SqlConnection(_cadena);
        await c.OpenAsync(ct);
        await using var cmd = new SqlCommand(sql, c);
        if (parametros != null) cmd.Parameters.AddRange(CopiarParametros(parametros));
        return await cmd.ExecuteNonQueryAsync(ct);
    }

    public async Task<T?> ScalarAsync<T>(string sql, IEnumerable<SqlParameter>? parametros = null, CancellationToken ct = default)
    {
        await using var c = new SqlConnection(_cadena);
        await c.OpenAsync(ct);
        await using var cmd = new SqlCommand(sql, c);
        if (parametros != null) cmd.Parameters.AddRange(CopiarParametros(parametros));
        var resultado = await cmd.ExecuteScalarAsync(ct);
        return resultado is null or DBNull ? default : (T)Convert.ChangeType(resultado, typeof(T));
    }

    // Cada SqlCommand debe recibir instancias propias de SqlParameter.
    // Un mismo parametro no puede pertenecer a dos colecciones de comandos.
    private static SqlParameter[] CopiarParametros(IEnumerable<SqlParameter> parametros) =>
        parametros.Select(p => (SqlParameter)((ICloneable)p).Clone()).ToArray();

    public static SqlParameter P(string nombre, object? valor) => new(nombre, valor ?? DBNull.Value);
    public static string? NullableString(SqlDataReader r, int index) => r.IsDBNull(index) ? null : r.GetString(index);
    public static bool Duplicado(SqlException e) => e.Number is 2601 or 2627;
    public static bool Relacion(SqlException e) => e.Number == 547;
}
