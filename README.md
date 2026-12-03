# Ejemplo: feature flags con tablas propias e IEvaluadorFlags

Feature flags para una aplicación multi-tenant con tablas propias en PostgreSQL, una API en .NET y un frontend en Angular 22.

```
catalogo (PostgreSQL)                API (.NET)                                  Frontend (Angular 22)
┌─────────────────────┐   cada 10 s  ┌──────────────────────────────────┐        ┌───────────────────┐
│ flags.flags         │◄─ ¿versión? ─│ RefrescoFlags (BackgroundService)│        │                   │
│ flags.overrides     │── recarga ──►│ CacheFlags  (foto en memoria)    │        │                   │
│ flags.version       │  si cambió   │ EvaluadorFlagsTablas : IEvaluador│◄─ GET ─│ Flags (servicio)  │
│ flags.auditoria     │              │ /me/contexto, /caja/cerrar       │  /me/  │ *siFlag, guard    │
└─────────────────────┘              └──────────────────────────────────┘contexto└───────────────────┘
```

- Las reglas viven en dos tablas. Se administran con funciones SQL y todo cambio queda auditado.
- Cada instancia de la API revisa cada 10 s un número de versión. Solo recarga las tablas cuando cambió.
- Los requests evalúan en memoria y nunca tocan la base por un flag.
- El frontend solo recibe `true` o `false` por flag en `/me/contexto`.

## Cómo correrlo

```bash
# 1) Base con los scripts aplicados (db/001 y db/002)
docker compose up -d

# 2) API en http://localhost:5080
cd api && dotnet run

# 3) Frontend en http://localhost:4200
cd web && npm install && npx ng serve
```

## Qué deberías ver

| Organización | nuevo_cierre_caja | chat_ia | Por qué |
| --- | --- | --- | --- |
| 5617 El Fogón (pro) | encendido | encendido | override de piloto; chat por plan pro |
| 4100 La Esquina (básico) | apagado | apagado | cae fuera del 10 % (su cubeta es 70); plan básico |
| 7001 Grupo Restaurantes (nivel 3, pro) | apagado | encendido | override en false aunque su cubeta (9) entra en el 10 %; chat por plan pro |

## Probar un cambio en vivo

Con la app abierta como La Esquina (4100), conéctate a la base y ejecuta:

```sql
select set_config('app.current_user', 'tu-correo@ejemplo.com', false);
select flags.forzar('nuevo_cierre_caja', 4100, true, 'Prueba');
```

En 10 s o menos la API ya responde el cierre nuevo para 4100. La pantalla lo muestra al tocar "Volver a pedir /me/contexto", o sola en el siguiente refresco.

Apagado de emergencia, para todos:

```sql
select flags.apagar('nuevo_cierre_caja');
select * from flags.auditoria order by id desc limit 5;   -- quién lo hizo y cuándo
```

## Las piezas

| Archivo | Qué hace |
| --- | --- |
| `db/001_flags.sql` | Tablas, versión, auditoría con trigger y funciones de administración (`crear`, `forzar`, `porcentaje`, `por_nivel_y_plan`, `apagar`, `reactivar`) |
| `db/002_datos_ejemplo.sql` | Los dos flags del ejemplo, creados con esas funciones |
| `api/Flags/IEvaluadorFlags.cs` | La interfaz. Es lo único que conocen los endpoints |
| `api/Flags/ReglasFlags.cs` | Foto inmutable de las tablas y la evaluación: apagado → override → nivel o plan → porcentaje → default |
| `api/Flags/RepositorioFlags.cs` | Lee las tablas con Npgsql, en una transacción de solo lectura |
| `api/Flags/CacheFlags.cs` | La foto vigente y `RefrescoFlags`, que la renueva cuando cambia la versión |
| `api/Flags/EvaluadorFlagsTablas.cs` | `IEvaluadorFlags` sobre la caché |
| `api/Program.cs` | Registro, primera carga al arrancar, `/me/contexto`, `/caja/cerrar` |
| `web/` | Igual que en el ejemplo anterior: servicio `Flags`, directiva `*siFlag` y guard `flag()` |

## Qué pasa si…

- **La base no responde:** la API sigue con la última foto buena y lo registra en el log.
- **La API arranca sin poder leer la base:** todos los flags quedan apagados (comportamiento seguro) hasta que la base responda.
- **Se cambia un flag:** cada instancia lo toma en 10 s o menos (`Flags:SegundosRevision`).
- **Se pide un flag que no existe:** responde `false`.

## Notas

- Los scripts SQL se probaron en PostgreSQL 16: tablas, funciones, auditoría y versión.
- El frontend compila con Angular 22.3.
- La API no se pudo compilar donde se armó el ejemplo. Al primer `dotnet build`, revisen las versiones de paquetes.
- El catálogo de organizaciones está en memoria (`Tenancy/Tenancy.cs`) para que el ejemplo corra solo. En una aplicación real viene de la base de catálogo.
- `/dev/token` y la clave JWT de `appsettings.json` son solo para el ejemplo.
