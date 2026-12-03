using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using Npgsql;
using FeatureFlags.Api.Flags;
using FeatureFlags.Api.Tenancy;

var builder = WebApplication.CreateBuilder(args);
var clave = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(builder.Configuration["Jwt:Clave"]!));

// Autenticación igual que hoy en las APIs: JWT con clave simétrica.
builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(o =>
    {
        o.MapInboundClaims = false; // conserva "CodOrganizacion" tal cual
        o.TokenValidationParameters = new()
        {
            ValidateIssuer = false,
            ValidateAudience = false,
            IssuerSigningKey = clave,
        };
    });
builder.Services.AddAuthorization();
builder.Services.AddCors(o => o.AddDefaultPolicy(p =>
    p.WithOrigins("http://localhost:4200").AllowAnyHeader().AllowAnyMethod()));

// Contexto multi-tenant: de qué organización es cada request
builder.Services.AddScoped<TenantContext>();
builder.Services.AddSingleton<ICatalogoTenants, CatalogoEnMemoria>();

// Flags con tablas propias en la base de catálogo.
builder.Services.AddKeyedSingleton("catalogo", (_, _) =>
    NpgsqlDataSource.Create(builder.Configuration.GetConnectionString("Catalogo")!));
builder.Services.Configure<OpcionesFlags>(builder.Configuration.GetSection("Flags"));
builder.Services.AddSingleton<RepositorioFlags>();
builder.Services.AddSingleton<CacheFlags>();
builder.Services.AddHostedService<RefrescoFlags>();
builder.Services.AddSingleton<IEvaluadorFlags, EvaluadorFlagsTablas>(); // ← la única línea que cambia si fuera PostHog

var app = builder.Build();

// Primera carga antes de recibir requests. Si falla, arranca con todo apagado y RefrescoFlags reintenta.
try
{
    var reglas = await app.Services.GetRequiredService<RepositorioFlags>().CargarAsync(CancellationToken.None);
    app.Services.GetRequiredService<CacheFlags>().Reemplazar(reglas);
}
catch (Exception ex)
{
    app.Logger.LogWarning(ex, "Arrancando sin flags: todos apagados hasta que la base responda");
}

app.UseCors();
app.UseAuthentication();
app.UseMiddleware<TenantMiddleware>(); // siempre después de UseAuthentication
app.UseAuthorization();

// El frontend pide esto al entrar, al cambiar de organización y cada 5 minutos.
app.MapGet("/me/contexto", (TenantContext t, IEvaluadorFlags flags) => new
{
    organizacion = t.OrganizacionId,
    nombre = t.Nombre,
    nivel = (int)t.Nivel,
    plan = t.Plan,
    flags = flags.EvaluarTodos(t),
}).RequireAuthorization();

// El backend vuelve a decidir con el mismo flag: ocultar el botón en la pantalla no basta.
app.MapPost("/caja/cerrar", (TenantContext t, IEvaluadorFlags flags) =>
    flags.EstaActivo("nuevo_cierre_caja", t)
        ? new { mensaje = $"Cierre NUEVO ejecutado para {t.Nombre}" }
        : new { mensaje = $"Cierre ACTUAL ejecutado para {t.Nombre}" })
    .RequireAuthorization();

// Solo para el ejemplo: emite un token como el del login real.
if (app.Environment.IsDevelopment())
{
    app.MapGet("/dev/token", (long org) =>
    {
        var token = new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
        {
            Subject = new ClaimsIdentity([new Claim("CodOrganizacion", org.ToString()), new Claim("CodUsuario", "1")]),
            Expires = DateTime.UtcNow.AddHours(8),
            SigningCredentials = new SigningCredentials(clave, SecurityAlgorithms.HmacSha256),
        });
        return new { token };
    });
}

app.Run();
