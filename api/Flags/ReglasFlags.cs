using System.Security.Cryptography;
using System.Text;
using FeatureFlags.Api.Tenancy;

namespace FeatureFlags.Api.Flags;

/// <summary>Una fila de flags.flags.</summary>
public sealed record Flag(
    string Clave,
    bool DefaultOn,
    int Porcentaje,
    IReadOnlySet<int> Niveles,
    IReadOnlySet<string> Planes,
    bool Apagado);

/// <summary>
/// Foto inmutable de las tablas en un momento dado. La caché la reemplaza entera
/// cuando cambia la versión, así nunca se evalúa con reglas a medio cargar.
/// </summary>
public sealed class ReglasFlags(
    long version,
    IReadOnlyDictionary<string, Flag> flags,
    IReadOnlyDictionary<(string Clave, long Org), bool> overrides)
{
    public static readonly ReglasFlags Vacias =
        new(0, new Dictionary<string, Flag>(), new Dictionary<(string, long), bool>());

    public long Version { get; } = version;
    public IEnumerable<string> Claves => flags.Keys;

    /// <summary>Orden: apagado → override → nivel o plan → porcentaje → default. Un flag desconocido es false.</summary>
    public bool Evaluar(string clave, long organizacion, int nivel, string plan)
    {
        if (!flags.TryGetValue(clave, out var f)) return false;
        if (f.Apagado) return false;
        if (overrides.TryGetValue((clave, organizacion), out var forzado)) return forzado;
        if (f.Niveles.Contains(nivel)) return true;
        if (f.Planes.Contains(plan)) return true;
        if (f.Porcentaje > 0 && Cubeta(clave, organizacion) < f.Porcentaje) return true;
        return f.DefaultOn;
    }

    /// <summary>
    /// 0 a 99, siempre igual para el mismo flag y organización: subir de 10 % a 20 %
    /// mantiene encendidas a las del 10 %. Nunca string.GetHashCode(), que cambia entre procesos.
    /// </summary>
    public static int Cubeta(string clave, long organizacion)
    {
        var hash = SHA256.HashData(Encoding.UTF8.GetBytes($"{clave}:{organizacion}"));
        return (int)(BitConverter.ToUInt32(hash, 0) % 100);
    }
}
