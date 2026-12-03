using FeatureFlags.Api.Tenancy;

namespace FeatureFlags.Api.Flags;

/// <summary>
/// La única puerta a los flags. Controladores, servicios y /me/contexto solo conocen esto.
/// Hoy lo implementa EvaluadorFlagsTablas; si mañana fuera PostHog, solo cambia el registro en Program.cs.
/// </summary>
public interface IEvaluadorFlags
{
    /// <summary>¿Está encendido este flag para la organización del request?</summary>
    bool EstaActivo(string clave, TenantContext tenant);

    /// <summary>Todos los flags evaluados. Es lo que viaja al frontend en /me/contexto.</summary>
    IReadOnlyDictionary<string, bool> EvaluarTodos(TenantContext tenant);
}
