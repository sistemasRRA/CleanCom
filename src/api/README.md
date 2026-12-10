# API

ASP.NET Core Web API (.NET 10) con SQL Server. Especificación: `docs/01-arquitectura.md`, `docs/02-modelo-de-datos.md`, `docs/03-reglas-de-negocio.md`, `docs/04-integraciones.md`.

Cómo está organizado el código, el recorrido de una petición, la diferencia con el MVC tradicional y los pasos para agregar un endpoint: [docs/10-guia-del-api.md](../../docs/10-guia-del-api.md).

## Proyectos

| Proyecto | Contenido |
| --- | --- |
| `CleanCom.Domain` | Entidades y reglas puras: configuración, catálogos, zonas, permisos, hora de negocio, geografía |
| `CleanCom.Application` | Casos de uso, DTOs y validaciones (FluentValidation) |
| `CleanCom.Infrastructure` | EF Core + SQL Server (`geography`, nombres en `snake_case`), Identity, JWT, auditoría, reloj |
| `CleanCom.Jobs` | Procesos nocturnos en Hangfire: estatus del CRM (00:05), paradas fijas (00:15), avisos de flota (00:30) y KPIs (1:00). El envío de avisos (cada 10 s) es un servicio aparte. `Jobs__Run=false` apaga los procesos en esa instancia del API (pruebas de integración) |
| `CleanCom.Api` | Controladores (`Controllers/`), autorización por pantalla, errores, OpenAPI y Swagger UI |
| `CleanCom.Tests` | Pruebas unitarias (xUnit) de las reglas de `docs/03-reglas-de-negocio.md` |
| `CleanCom.IntegrationTests` | Pruebas de integración: el API completo (`WebApplicationFactory`) sobre SQL Server real, con flujos de punta a punta |
| `database/migrations` (`CleanCom.Migrations`) | Migraciones de EF Core; no se editan a mano |

## Primera vez

Requisitos: SDK de .NET 10, `dotnet-ef` (`dotnet tool install -g dotnet-ef`) y SQL Server con una base vacía (`cleancom_dev`).

Los secretos van en `user-secrets`, nunca en `appsettings.json`. Las claves están en [.env.example](.env.example).

```bash
cd src/api/CleanCom.Api
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Server=127.0.0.1;Database=cleancom_dev;User Id=...;Password=...;TrustServerCertificate=True;"
dotnet user-secrets set "Jwt:Key" "<al menos 32 caracteres aleatorios>"
dotnet user-secrets set "Seed:Admin:UserName" "admin"
dotnet user-secrets set "Seed:Admin:Password" "<contraseña inicial>"
```

Al arrancar, si no hay ningún usuario de Administración, se crea el de `Seed:Admin`. Debe cambiar su contraseña en el primer acceso.

## Comandos (desde la raíz del repositorio)

```bash
# Aplicar migraciones
dotnet ef database update --project database/migrations/CleanCom.Migrations.csproj --startup-project src/api/CleanCom.Api

# Nueva migración
dotnet ef migrations add <Name> --project database/migrations/CleanCom.Migrations.csproj --startup-project src/api/CleanCom.Api

# Compilar y probar (las pruebas de integración necesitan SQL Server; ver abajo)
dotnet build src/api/CleanCom.slnx
dotnet test src/api/CleanCom.slnx

# Correr el API (http://localhost:5111; Swagger en /swagger, documento OpenAPI en /openapi/v1.json, solo en Development)
dotnet run --project src/api/CleanCom.Api --launch-profile http
```

## Pruebas de integración

`CleanCom.IntegrationTests` levanta el API completo sobre una base SQL Server desechable con todas las migraciones, la usa y la borra al terminar. Solo se reemplazan dos cosas: el código de acceso se lee en lugar de enviarse y los procesos de fondo no corren (la prueba manda los avisos cuando le toca).

- **En tu equipo:** con la variable `CLEANCOM_TEST_SQL` apuntando al servidor (sin base), se crea ahí una base `cleancom_it_…`. Con SQL Server Express:
  ```powershell
  setx CLEANCOM_TEST_SQL "Server=.\SQLEXPRESS;Trusted_Connection=True;TrustServerCertificate=True;"
  ```
  (Abre una terminal nueva después de `setx`.) Sin la variable, usan Docker.
- **En CI:** un contenedor de SQL Server (Testcontainers).
- **Qué cubren:** `/health`, entrar y cambiar la contraseña inicial, permisos por pantalla (ver contra editar, la app del invitado contra oficina), baja lógica, y el flujo de la app del invitado: código, perfil, dirección en zona, disponibilidad, agendar, aviso al invitado, campana de oficina e historial del pedido.
- **Una prueba nueva** usa `ApiFactory` (`AdminAsync`, `InvitadoAsync`, `ScenarioAsync` con una ruta y zona listas) y llama al API como lo hacen la web y las apps.

## Motor de rutas

Los tiempos de traslado y el orden de Optimizar salen del motor elegido en la sección `Routing` de `appsettings.json` (o variables `Routing__TravelTimes`, `Routing__Optimizer`). Cambiar de motor es configuración y reinicio, sin código. Regla en [docs/03-reglas-de-negocio.md](../../docs/03-reglas-de-negocio.md), Rutas y optimización.

| Clave | Valores hoy | Qué hace |
| --- | --- | --- |
| `TravelTimes` | `LineaRecta`, `GraphHopper` | Quién responde "cuánto se tarda de A a B" (`ITravelTimeProvider`). `GraphHopper` necesita el servidor de `deploy/graphhopper` |
| `Optimizer` | `Propio` | Quién responde "en qué orden" al presionar Optimizar (`IRouteOptimizer`) |
| `CacheDays` | 30 | Días que se usa un traslado guardado en `travel_legs` antes de volver a pedirlo (solo motores con costo) |
| `TimeoutSeconds` | 10 | Espera máxima al motor; después se usan la línea recta y el optimizador propio, y la ruta lo avisa |
| `GraphHopper:Url`, `Profile`, `Parallelism` | `http://localhost:8989/`, `car`, 8 | El servidor de GraphHopper; trayectos pedidos a la vez (su versión libre no tiene matriz: una petición por trayecto) |

Un valor desconocido detiene el API al arrancar. **Agregar un motor** (VROOM, Google): una clase en `CleanCom.Infrastructure/Routing` que implemente la interfaz, registrada con su nombre en `RoutingSetup.AddRouteProviders`, y el nombre en `RoutingOptions.TravelTimesProviders` u `Optimizers`. URLs y llaves van en la configuración (las llaves en variables de entorno o `user-secrets`). Las pruebas de `RoutingProvidersTests` muestran el contrato: cada parada una vez, respaldo cuando falla y traslados guardados.

## Salud

`GET /health` (sin sesión) responde 200 `Healthy` cuando el API está arriba y llega a SQL Server, y 503 `Unhealthy` si no. Lo usan el proxy y el monitoreo del VPS.

## Reglas de compilación

`Directory.Build.props` (raíz del repositorio) fija .NET 10, `nullable`, los analizadores de .NET y **advertencias como errores**: una advertencia rompe la compilación. `.editorconfig` define el estilo de C# (namespaces de archivo, `using` fuera del namespace, nombres en PascalCase). Las versiones de los paquetes NuGet están solo en `Directory.Packages.props`: en un `.csproj` se escribe `<PackageReference Include="…" />` sin versión.

## Convenciones

- Código y comentarios en inglés; términos de dominio en español (`Ruta`, `Zona`, `CupoParadas`); mensajes al usuario en español. Ver la sección Nombres de [CLAUDE.md](../../CLAUDE.md).
- Tablas y columnas en `snake_case` (`rutas.cupo_paradas`). `SnakeCaseNaming` las deriva del código; no se escriben a mano.
- Toda hora de negocio pasa por `IBusinessClock` (Ciudad de México); en base se guarda UTC.
- Valores configurables con `ISettingService` y las claves de `SettingKeys`; nunca fijos en código.
- Un controlador por recurso, delgado: recibe la petición y llama al servicio de `CleanCom.Application`. Las reglas no van en el controlador. Las URLs van en español, como en `docs/pantallas`.
- Un tipo por archivo. En `CleanCom.Application`, cada área (`Access`, `Catalogs`, `Operations`...) tiene:
  - `Models/`: lo que entra (`...Request`) y lo que sale (`...Dto`) del API.
  - `Validators/`: las reglas de FluentValidation de cada request, con `WithName` o `WithMessage` en español.
  - En la raíz del área, los servicios (`CatalogService`) y sus interfaces (`IUserService`).
  - Todo el área comparte un namespace (`CleanCom.Application.Catalogs`), sin importar la carpeta.
- Las entidades (tablas) viven en `CleanCom.Domain`.
- Todo endpoint pide sesión salvo los marcados `[AllowAnonymous]`. Los permisos se piden por pantalla con `[RequireScreen(Screens.X, AccessLevel.Edit)]`.
- En Swagger, inicia sesión con `POST /auth/login`, copia `accessToken` y pégalo en **Authorize**.
- Errores como ProblemDetails en español: 400 validación o regla, 401, 403, 404, 409.
- JSON en camelCase con enums como texto (`"Monday"`, `"Tienda"`).
