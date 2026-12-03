using System.Security.Claims;

namespace FeatureFlags.Api.Tenancy;

public enum NivelTenant { Compartido = 1, BaseDedicada = 2, InfraDedicada = 3 }

/// <summary>Datos de la organización del request actual.</summary>
public sealed class TenantContext
{
    public bool Resuelto { get; private set; }
    public long OrganizacionId { get; private set; }
    public string Nombre { get; private set; } = "";
    public NivelTenant Nivel { get; private set; }
    public string Plan { get; private set; } = "";

    internal void Fijar(TenantInfo info)
    {
        if (Resuelto) throw new InvalidOperationException("El contexto ya se fijó en este request.");
        (OrganizacionId, Nombre, Nivel, Plan, Resuelto) = (info.OrganizacionId, info.Nombre, info.Nivel, info.Plan, true);
    }
}

public sealed record TenantInfo(long OrganizacionId, string Nombre, NivelTenant Nivel, string Plan);

/// <summary>En una aplicación real esto lee la base de catálogo con caché. Aquí es una lista fija.</summary>
public interface ICatalogoTenants
{
    TenantInfo? Obtener(long organizacionId);
}

public sealed class CatalogoEnMemoria : ICatalogoTenants
{
    private static readonly Dictionary<long, TenantInfo> Organizaciones = new()
    {
        [5617] = new(5617, "Restaurante El Fogón", NivelTenant.Compartido, "pro"),
        [4100] = new(4100, "Pulpería La Esquina", NivelTenant.Compartido, "basico"),
        [7001] = new(7001, "Grupo Restaurantes, sucursal 1", NivelTenant.InfraDedicada, "pro"),
    };

    public TenantInfo? Obtener(long organizacionId) => Organizaciones.GetValueOrDefault(organizacionId);
}

/// <summary>
/// Lee la organización del token (nunca del body, la URL ni un header)
/// y llena el TenantContext. Va después de UseAuthentication.
/// </summary>
public sealed class TenantMiddleware(RequestDelegate siguiente)
{
    public async Task InvokeAsync(HttpContext http, TenantContext tenant, ICatalogoTenants catalogo)
    {
        var claim = http.User.FindFirstValue("CodOrganizacion");
        if (long.TryParse(claim, out var org))
        {
            var info = catalogo.Obtener(org);
            if (info is null)
            {
                http.Response.StatusCode = StatusCodes.Status403Forbidden;
                return;
            }
            tenant.Fijar(info);
        }
        await siguiente(http);
    }
}
