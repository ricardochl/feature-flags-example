using FeatureFlags.Api.Tenancy;

namespace FeatureFlags.Api.Flags;

/// <summary>
/// IEvaluadorFlags con tablas propias. No toca la base: evalúa en memoria con la
/// foto que mantiene RefrescoFlags. Cada request cuesta microsegundos.
/// </summary>
public sealed class EvaluadorFlagsTablas(CacheFlags cache) : IEvaluadorFlags
{
    public bool EstaActivo(string clave, TenantContext t) =>
        cache.Actual.Evaluar(clave, t.OrganizacionId, (int)t.Nivel, t.Plan);

    public IReadOnlyDictionary<string, bool> EvaluarTodos(TenantContext t)
    {
        var reglas = cache.Actual; // una sola foto para todo el diccionario
        return reglas.Claves.ToDictionary(c => c, c => reglas.Evaluar(c, t.OrganizacionId, (int)t.Nivel, t.Plan));
    }
}
