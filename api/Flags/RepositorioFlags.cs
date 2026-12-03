using Npgsql;

namespace FeatureFlags.Api.Flags;

/// <summary>Lee las tablas de flags de la base de catálogo. Solo lectura (rol catalogo_lector).</summary>
public sealed class RepositorioFlags([FromKeyedServices("catalogo")] NpgsqlDataSource catalogo)
{
    /// <summary>Consulta barata que se hace cada pocos segundos.</summary>
    public async Task<long> VersionAsync(CancellationToken ct)
    {
        await using var cmd = catalogo.CreateCommand("select valor from flags.version where id = 1");
        return (long)(await cmd.ExecuteScalarAsync(ct))!;
    }

    /// <summary>Carga todo. Solo se llama cuando la versión cambió.</summary>
    public async Task<ReglasFlags> CargarAsync(CancellationToken ct)
    {
        await using var conexion = await catalogo.OpenConnectionAsync(ct);
        // Una transacción de solo lectura: versión, flags y overrides salen de la misma foto.
        await using var tx = await conexion.BeginTransactionAsync(System.Data.IsolationLevel.RepeatableRead, ct);

        long version;
        await using (var cmd = new NpgsqlCommand("select valor from flags.version where id = 1", conexion, tx))
            version = (long)(await cmd.ExecuteScalarAsync(ct))!;

        var flags = new Dictionary<string, Flag>();
        await using (var cmd = new NpgsqlCommand(
            "select clave, default_on, porcentaje, niveles, planes, apagado from flags.flags", conexion, tx))
        await using (var r = await cmd.ExecuteReaderAsync(ct))
        {
            while (await r.ReadAsync(ct))
            {
                var clave = r.GetString(0);
                flags[clave] = new Flag(
                    clave,
                    DefaultOn: r.GetBoolean(1),
                    Porcentaje: r.GetInt16(2),
                    Niveles: r.GetFieldValue<short[]>(3).Select(n => (int)n).ToHashSet(),
                    Planes: r.GetFieldValue<string[]>(4).ToHashSet(),
                    Apagado: r.GetBoolean(5));
            }
        }

        var overrides = new Dictionary<(string, long), bool>();
        await using (var cmd = new NpgsqlCommand(
            "select clave, codorganizacion, valor from flags.overrides", conexion, tx))
        await using (var r = await cmd.ExecuteReaderAsync(ct))
        {
            while (await r.ReadAsync(ct))
                overrides[(r.GetString(0), r.GetInt64(1))] = r.GetBoolean(2);
        }

        await tx.CommitAsync(ct);
        return new ReglasFlags(version, flags, overrides);
    }
}
