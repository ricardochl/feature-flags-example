using Microsoft.Extensions.Options;

namespace FeatureFlags.Api.Flags;

public sealed class OpcionesFlags
{
    /// <summary>Cada cuánto se revisa si cambió la versión. Es lo que tarda un cambio en llegar a esta instancia.</summary>
    public int SegundosRevision { get; set; } = 10;
}

/// <summary>Las reglas vigentes en memoria de esta instancia. Singleton.</summary>
public sealed class CacheFlags
{
    private volatile ReglasFlags _actual = ReglasFlags.Vacias;

    /// <summary>
    /// Nunca es null. Si la API arrancó sin poder leer la base, son reglas vacías:
    /// todos los flags apagados, que es el comportamiento seguro.
    /// </summary>
    public ReglasFlags Actual => _actual;

    internal void Reemplazar(ReglasFlags nuevas) => _actual = nuevas;
}

/// <summary>
/// Cada N segundos pregunta la versión. Si cambió, recarga las tablas y reemplaza la foto.
/// Si la base no responde, se queda con la última foto buena.
/// </summary>
public sealed class RefrescoFlags(
    RepositorioFlags repositorio,
    CacheFlags cache,
    IOptions<OpcionesFlags> opciones,
    ILogger<RefrescoFlags> log) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken ct)
    {
        using var reloj = new PeriodicTimer(TimeSpan.FromSeconds(opciones.Value.SegundosRevision));
        do
        {
            try
            {
                var version = await repositorio.VersionAsync(ct);
                if (version != cache.Actual.Version)
                {
                    cache.Reemplazar(await repositorio.CargarAsync(ct));
                    log.LogInformation("Flags recargados: versión {Version}", cache.Actual.Version);
                }
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                log.LogWarning(ex, "No se pudieron leer los flags; se sigue con la versión {Version}", cache.Actual.Version);
            }
        }
        while (await reloj.WaitForNextTickAsync(ct));
    }
}
