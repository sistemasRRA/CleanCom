# Guía del API

Cómo está organizado el código del API, cómo viaja una petición y cómo agregar un endpoint nuevo. Para instalar y correr el API ver [src/api/README.md](../src/api/README.md); para la arquitectura general, [01-arquitectura.md](01-arquitectura.md).

## En una frase

Es **MVC sin la V**, con la lógica fuera del controlador:

- **Controladores:** reciben la petición y regresan JSON.
- **Servicios:** aplican las reglas y guardan en la base.
- **Pantallas:** las dibujan la web (React) y las apps (Expo). El API no genera HTML.

## Nombres

El código y sus comentarios van en inglés; los términos de dominio del [glosario](glosario.md) se quedan en español dentro del nombre (`Ruta`, `Zona`, `CupoParadas`, `LineaServicio`, `Operador`). Todo lo que ve el usuario (pantallas, mensajes de error y de validación) va en español de México. La tabla completa está en la sección Nombres de [CLAUDE.md](../CLAUDE.md).

| Capa | Ejemplo |
| --- | --- |
| Clase y método | `CatalogService.CreateRutaAsync` |
| JSON | `{ "code": "F", "name": "Ruta Florida", "cupoParadas": 14, "active": true }` |
| Tabla y columna | `rutas.cupo_paradas` (`snake_case`, lo pone `SnakeCaseNaming`) |
| URL | `POST /rutas` (en español, como en las fichas de `docs/pantallas`) |
| Mensaje | `"Ya existe la ruta F."` |

## Proyectos

```
src/api/
├── CleanCom.Api/              Controladores, permisos, manejo de errores, Swagger
├── CleanCom.Application/      Servicios (casos de uso), modelos de entrada y salida, validadores
├── CleanCom.Domain/           Entidades (tablas) y reglas puras, sin base de datos ni HTTP
├── CleanCom.Infrastructure/   EF Core, SQL Server, Identity, JWT, reloj; después Google, WhatsApp, POS
├── CleanCom.Jobs/             Procesos nocturnos de Hangfire (estatus del CRM, paradas fijas, avisos de flota, KPIs) y envío de avisos
├── CleanCom.Tests/            Pruebas unitarias xUnit (reglas)
└── CleanCom.IntegrationTests/ Pruebas de integración: el API completo sobre SQL Server real
database/migrations/           Migraciones de EF Core (proyecto CleanCom.Migrations)
```

Quién puede usar a quién (las flechas no se invierten):

```
Api ──► Application ──► Domain
 │                        ▲
 └──► Infrastructure ─────┘   (Infrastructure también usa Application)
```

- `Domain` no depende de nada. Ahí van las reglas que se prueban sin base de datos, por ejemplo qué días de visita hereda una zona EXT.
- `Application` no sabe de HTTP ni de SQL Server: trabaja con la interfaz `ICleanComDbContext`.
- Los modelos van en `Application` y no en `Api`, porque los servicios los usan y `Application` no puede depender de `Api`.

## Dónde está cada cosa

Cada área (`Access`, `Catalogs`, `Operations` y las que vengan, como `Agenda` o `Pedidos`) sigue el mismo acomodo, un tipo por archivo:

```
CleanCom.Api/Controllers/RutasController.cs                       ← URL y permisos
CleanCom.Application/Catalogs/
├── Models/SaveRutaRequest.cs                                     ← lo que entra
├── Models/RutaDto.cs                                             ← lo que sale
├── Validators/SaveRutaValidator.cs                               ← datos válidos
└── CatalogService.cs                                             ← reglas y guardado
CleanCom.Domain/Catalogs/Ruta.cs                                  ← la tabla
CleanCom.Infrastructure/Persistence/Configurations.cs             ← cómo se mapea la tabla (RutaConfig)
```

| Pregunta | Archivo |
| --- | --- |
| ¿Qué URL es y quién puede entrar? | `Api/Controllers/RutasController.cs` |
| ¿Qué datos llegan? | `Application/Catalogs/Models/SaveRutaRequest.cs` |
| ¿Qué datos salen? | `Application/Catalogs/Models/RutaDto.cs` |
| ¿Los datos son válidos? | `Application/Catalogs/Validators/SaveRutaValidator.cs` |
| ¿Qué hace y qué reglas aplica? | `Application/Catalogs/CatalogService.cs` |
| ¿Cómo es la tabla? | `Domain/Catalogs/Ruta.cs` y `RutaConfig` |

Los archivos de un área comparten namespace aunque estén en subcarpetas: `CleanCom.Application.Catalogs`.

## Recorrido de una petición

Ejemplo: la oficina crea la Ruta F.

1. **La web manda** `POST /rutas` con `{ "code": "F", "name": "Ruta Florida", "color": "#1E88E5" }` y el token en el encabezado `Authorization: Bearer ...`.
2. **Autenticación y permisos.** ASP.NET valida el token y revisa el atributo del controlador:
   ```csharp
   [HttpPost]
   [RequireScreen(Screens.Operacion, AccessLevel.Edit)]
   public async Task<IActionResult> Create(SaveRutaRequest request, CancellationToken ct)
   ```
   Sin token responde 401. Sin permiso de editar Operación responde 403.
3. **El controlador pasa el trabajo** al servicio y no hace nada más:
   ```csharp
   var ruta = await service.CreateRutaAsync(request, ct);
   return Created($"/rutas/{ruta.Id}", ruta);
   ```
4. **El servicio valida** con `SaveRutaValidator`. Si un dato está mal lanza una excepción y la respuesta es 400 con los mensajes en español.
5. **El servicio aplica las reglas.** Si ya existe una ruta F lanza `ConflictException` y la respuesta es 409.
6. **El servicio guarda** con EF Core. El `AuditInterceptor` llena `CreatedAt` y `CreatedBy` solo.
7. **Respuesta:** 201 con el `RutaDto` en JSON.

Ni el controlador ni el servicio escriben respuestas de error. `ErrorHandler` convierte las excepciones en respuestas `ProblemDetails`:

| Excepción | Respuesta |
| --- | --- |
| `ValidationException` (FluentValidation) | 400, con `errors` por campo |
| `DomainException` (regla de negocio) | 400 |
| `UnauthorizedException` | 401 |
| `NotFoundException` | 404 |
| `ConflictException` | 409 |
| JSON vacío o mal formado | 400 "Revisa el formato de los datos enviados." |

## Diferencia con el MVC tradicional

En el MVC tradicional, un solo proyecto tiene `Controllers/`, `Models/` y `Views/`, y el controlador lo hace todo:

```csharp
public IActionResult Create(Ruta ruta)                     // recibe la entidad directo
{
    if (!ModelState.IsValid) return View(ruta);            // valida con [Required]
    if (_db.Rutas.Any(r => r.Code == ruta.Code)) ...       // regla de negocio
    _db.Rutas.Add(ruta); _db.SaveChanges();                // guarda
    return RedirectToAction("Index");                      // regresa una página HTML
}
```

| | MVC tradicional | CleanCom |
| --- | --- | --- |
| Qué regresa | Páginas HTML (Views) | JSON |
| Dónde están las reglas | En el controlador | En el servicio |
| Qué hace el controlador | Todo | Recibe y entrega |
| Models | Una clase sirve para tabla, formulario y respuesta | Tres: entidad (tabla), `Request` (entra) y `Dto` (sale) |
| Validación | `[Required]`, `[MaxLength]` en el modelo | Validador de FluentValidation aparte |
| Proyectos | Uno | Varios, por capa |

Por qué aquí no conviene el tradicional:

- **No hay Views.** La oficina es React y los choferes e invitados usan apps.
- **Varios clientes comparten reglas.** Agendar una recolección lo hacen la oficina, la app del invitado y los procesos de Hangfire. Si la regla estuviera en un controlador, Hangfire no podría usarla y habría que copiarla.
- **Modelos separados por seguridad.** Si un controlador recibe la entidad `User`, alguien podría mandar `"role": "Administracion"`. Con `CreateUserRequest` solo entran los campos que se deciden.
- **Pruebas.** `docs/03-reglas-de-negocio.md` pide una prueba por regla, y las reglas en servicios y en `Domain` se prueban sin levantar el API.

En un sistema pequeño, solo web y con pocas reglas, el MVC tradicional (o un solo proyecto con `Controllers`, `Models` y `Services`) es suficiente. CleanCom tiene web, dos apps, procesos programados y muchas reglas, y por eso usa capas.

## Cómo agregar un endpoint

Ejemplo: un catálogo nuevo de "Colores de prenda". Los pasos son los mismos para cualquier recurso.

1. **Entidad** en `CleanCom.Domain/<Area>/GarmentColor.cs`. Hereda de `Entity` y, si se puede dar de baja, implementa `IActivatable`. Las reglas que no necesitan base de datos van aquí como métodos.
2. **Mapeo a tabla** en `CleanCom.Infrastructure/Persistence/Configurations.cs`: una clase `GarmentColorConfig : IEntityTypeConfiguration<GarmentColor>` con `ToTable("GarmentColors")`, longitudes e índices únicos. `SnakeCaseNaming` lo convierte en `garment_colors`; no escribas nombres en `snake_case` a mano salvo en filtros SQL (`HasFilter("[user_id] IS NOT NULL")`).
3. **DbSet**: agrega `DbSet<GarmentColor> GarmentColors` en `ICleanComDbContext` (Application) y en `CleanComDbContext` (Infrastructure).
4. **Migración**, desde la raíz del repositorio, sin editar a mano los archivos generados:
   ```bash
   dotnet ef migrations add GarmentColors --project database/migrations/CleanCom.Migrations.csproj --startup-project src/api/CleanCom.Api
   dotnet ef database update --project database/migrations/CleanCom.Migrations.csproj --startup-project src/api/CleanCom.Api
   ```
5. **Modelos** en `CleanCom.Application/<Area>/Models/`: `GarmentColorDto.cs` (sale) y `SaveGarmentColorRequest.cs` (entra), como `record`.
6. **Validador** en `CleanCom.Application/<Area>/Validators/SaveGarmentColorValidator.cs`. Cada regla lleva `WithName("Nombre")` o un `WithMessage` en español, porque el mensaje llega al usuario. Se registra solo: no hay que darlo de alta.
7. **Servicio** en `CleanCom.Application/<Area>/`: valida, aplica reglas, guarda y regresa el Dto. Para errores usa `NotFoundException`, `ConflictException` o `DomainException` con el mensaje en español; nunca regreses códigos HTTP desde el servicio. Un servicio nuevo se registra en `CleanCom.Application/DependencyInjection.cs`.
8. **Controlador** en `CleanCom.Api/Controllers/GarmentColorsController.cs`. La URL va en español:
   ```csharp
   [ApiController]
   [Route("colores-prenda")]
   [Tags("Catálogos")]
   public class GarmentColorsController(CatalogService service) : ControllerBase
   {
       [HttpGet]
       public Task<IReadOnlyList<GarmentColorDto>> List(CancellationToken ct) => service.ListGarmentColorsAsync(ct);

       [HttpPost]
       [RequireScreen(Screens.Operacion, AccessLevel.Edit)]
       [ProducesResponseType<GarmentColorDto>(StatusCodes.Status201Created)]
       public async Task<IActionResult> Create(SaveGarmentColorRequest request, CancellationToken ct)
       {
           var color = await service.CreateGarmentColorAsync(request, ct);
           return Created($"/colores-prenda/{color.Id}", color);
       }
   }
   ```
9. **Pruebas** en `CleanCom.Tests/<Area>/` para cada regla nueva, con los ejemplos de `docs/03-reglas-de-negocio.md`, y una prueba de integración en `CleanCom.IntegrationTests` para cada flujo nuevo de punta a punta (endpoint, permisos y base de datos). Ver [src/api/README.md](../src/api/README.md#pruebas-de-integración).
10. **Cliente de la web**: con el API corriendo, `npm run api:types` y `npm run typecheck` en `src/web`. TypeScript marca cada pantalla afectada si un DTO cambió.
11. **Documentación**: actualiza la ficha de la pantalla en `docs/pantallas/` y, si cambió una regla, `docs/03-reglas-de-negocio.md`.

Reglas que no se rompen:

- Ningún valor de negocio fijo en código (cortes, cupos, metas, minutos). Se leen con `ISettingService` y las claves de `SettingKeys`.
- Ninguna hora con `DateTime.Now`. La hora de Ciudad de México sale de `IBusinessClock`; en la base se guarda UTC.
- El controlador no lleva lógica. Si una pantalla necesita un cálculo, se hace en un servicio y se expone en un endpoint.
- La web y las apps no repiten reglas: llaman al API.

## Permisos

- Todo endpoint pide sesión, salvo los marcados `[AllowAnonymous]` (login, renovar y cerrar sesión).
- Los permisos son por pantalla: `[RequireScreen(Screens.X, AccessLevel.View | Edit)]`. Edit incluye View. No viajan en el token: `ScreenRequirementHandler` toma el rol del token y consulta `IPermissionStore` (caché en memoria que `RoleService` limpia al guardar), así un cambio en Roles y permisos aplica en la siguiente petición. La sesión (`/auth/login`, `/auth/yo`) los entrega como `pantalla:view` o `pantalla:edit` para que el cliente arme el menú.
- Las pantallas están en `CleanCom.Domain/Access/Access.cs` (`Screens`) y los permisos de cada rol en la tabla `role_permissions`. Agregar un rol no requiere tocar código.
- Mientras el usuario no cambie su contraseña inicial, su token solo sirve en endpoints con `[Authorize(Policies.SignedIn)]` (`/auth/yo` y `/auth/cambiar-contrasena`).

## Probar con Swagger

1. Corre el API: `dotnet run --project src/api/CleanCom.Api --launch-profile http`.
2. Abre http://localhost:5111/swagger.
3. Ejecuta `POST /auth/login` con `userName` y `password`. Copia el `accessToken` de la respuesta.
4. Pulsa **Authorize**, pega el token y confirma. Swagger lo recuerda al recargar.
5. Si el usuario debe cambiar su contraseña, hazlo con `POST /auth/cambiar-contrasena` e inicia sesión de nuevo.

## Probar con Postman

La colección [postman/CleanCom.postman_collection.json](postman/CleanCom.postman_collection.json) recorre todo el API en orden: sesión, configuración, catálogos (incluida la regla de las zonas EXT), usuarios y cierre de sesión. Cada request trae sus pruebas.

1. Postman → Import → `docs/postman/CleanCom.postman_collection.json`.
2. En las variables de la colección llena `baseUrl`, `userName` y `password` (en "valor actual", que no se exporta). Si el usuario aún debe cambiar su contraseña inicial, llena también `newPassword`.
3. Corre en orden, uno por uno o con el Runner. Los scripts guardan tokens e IDs, y cada corrida usa un sufijo distinto para no chocar con la anterior.

Los pasos marcados "(escribe)" crean datos de prueba: úsala contra `cleancom_dev`. Desde la terminal: `postman collection run docs/postman/CleanCom.postman_collection.json --env-var "password=..."`.

Swagger y el documento `/openapi/v1.json` solo se publican en Development. Del documento OpenAPI se genera el cliente tipado de la web y las apps; no se escriben a mano los tipos de las respuestas.

## Probar con la web de oficina

Con el API corriendo: `cd src/web`, `npm install` y `npm run dev`, y abre http://localhost:5173. Vite reenvía `/api/*` al API, así que no hace falta CORS en desarrollo. Detalles en [src/web/README.md](../src/web/README.md).

El JSON del API usa números estrictos (`NumberHandling = Strict`): un id enviado como texto (`"5"`) es un 400. Así el cliente generado tipa los números como `number`. En producción, la web vive en otro subdominio y su origen va en `Cors:Origins`.

Paginado en las tablas: las listas que pueden crecer a miles (hoy Clientes CRM) se paginan en el API con `pagina` y `porPagina`, y la web usa `<Pagination>`. Los catálogos y listas cortas llegan completos y se paginan en la web con `usePaged` (25 por página; la barra no aparece si todo cabe en una). Ambos están en `src/web/src/shared/components/Pagination.tsx`.

## Compilar, probar y publicar

Se compila la solución y se publica solo `CleanCom.Api`; los demás proyectos se copian como `.dll`.

```bash
dotnet build src/api/CleanCom.slnx
dotnet test src/api/CleanCom.slnx
dotnet publish src/api/CleanCom.Api -c Release -o publish
```

Las migraciones se aplican aparte. Para el servidor conviene un script que se puede correr más de una vez:

```bash
dotnet ef migrations script --idempotent --project database/migrations/CleanCom.Migrations.csproj --startup-project src/api/CleanCom.Api -o migration.sql
```

El despliegue en el VPS se describe en [07-despliegue-vps.md](07-despliegue-vps.md).

## Endpoints actuales

| Grupo | Ruta | Permiso |
| --- | --- | --- |
| Sesión | `POST /auth/login`, `/auth/renovar`, `/auth/cerrar` | Ninguno |
| Sesión | `POST /auth/cambiar-contrasena`, `GET /auth/yo` | Sesión, aunque falte cambiar la contraseña |
| Sesión | `POST /auth/olvide-contrasena` (`userName`: usuario o correo; siempre 204), `POST /auth/restablecer-contrasena` (`token` de la liga del correo, `newPassword`; 204) (límite por IP) | Ninguno |
| Mi perfil | `GET /perfil`, `PUT /perfil` (nombre, correo y teléfono), `POST /perfil/foto`, `GET /perfil/foto`, `DELETE /perfil/foto` (multipart, campo `file`; JPG, PNG o WebP de hasta 5 MB) | Sesión; siempre el usuario de la sesión |
| Usuarios | `GET/POST /usuarios` (`?role=`), `PUT /usuarios/{id}`, `POST /usuarios/{id}/restablecer` (manda la contraseña temporal por correo y responde si salió), `POST|GET|DELETE /usuarios/{id}/foto` (multipart, campo `file`) | Usuarios: View para leer, Edit para cambiar |
| Usuarios | `GET/POST /operadores` (`?includeInactive=`), `PUT /operadores/{id}` (con `usualUnidadId`) | Usuarios |
| Usuarios | `GET /usuarios/roles` (roles que se pueden asignar: nunca Invitado; SuperUser solo si quien pide es SuperUser) | Usuarios: View |
| Roles y permisos | `GET /roles` (con sus permisos y cuántos usuarios tiene), `GET /roles/pantallas` | Roles y permisos: View |
| Roles y permisos | `POST /roles`, `PUT /roles/{id}` (nombre visible), `PUT /roles/{id}/permisos` (aplica en la siguiente petición de sus usuarios), `DELETE /roles/{id}` (solo roles creados por oficina y sin usuarios) | Roles y permisos: Edit |
| Bitácora | `GET /bitacora?entidad=&id=&usuario=&desde=&hasta=&pagina=&porPagina=` | Solo SuperUser y Administración (política `Administrators`) |
| Procesos | `GET /procesos`, `POST /procesos/{id}/ejecutar`, `POST /procesos/panel` (liga de un minuto al panel de Hangfire, `/hangfire`) | Solo SuperUser y Administración |
| Configuración | `GET/PUT /configuracion`, `GET /configuracion/historial` (`?key=`) | Operación |
| Catálogos | `/rutas`, `/zonas` (y `PUT /zonas/{id}/dias`), `/lugares`, `/tipos-parada`, `/lineas-servicio`, `/motivos` (`?type=`), `/dias-inhabiles` (`?from=&to=`), `/cobertura` (`?search=&zonaId=`) | Leer: sesión. Cambiar: Operación Edit |
| Agenda | `GET /agenda/tablero` (`?from=&days=`) | Agendar: View |
| Agenda | `POST /agenda/disponibilidad`, `POST /agenda/agendar` (con `prendas: [{ precioId, quantity }]` opcional) | Agendar o App del invitado: View para consultar, Edit para agendar (políticas `UsesAgenda`, `SchedulesAgenda`). Con rol Invitado aplican sus reglas |
| App del invitado | `POST /auth/codigo`, `POST /auth/verificar` (con `forgotPin`; responde `needsPin`), `POST /auth/pin` (celular y PIN) (límite por IP) | Ninguno |
| App del invitado | `GET/PUT /auth/pin` (`hasPin`; crear, o cambiar con `currentPin`), `POST /auth/pin/comprobar` (204) | App del invitado: View |
| App del invitado | `GET /yo/legal` (lo que falta aceptar), `POST /yo/legal/aceptar` (`documentIds`), `POST /yo/eliminar-cuenta` (204; 400 con un pedido en curso) | App del invitado: View |
| Documentos legales | `GET /legal/{slug}` (`aviso-de-privacidad`, `terminos-y-condiciones`; versión vigente) | Ninguno |
| Documentos legales | `GET /legal` (todas las versiones), `POST /legal` (publica una versión nueva con `askAgain`) | Operación: View para leer, Edit para publicar |
| App del invitado | `GET|PUT /yo`, `GET|POST|PUT|DELETE /yo/direcciones`, `GET /yo/pedidos`, `GET /yo/pedidos/{id}/seguimiento` (con `chofer.plate` y `chofer.photoVersion` mientras va en camino), `GET /yo/pedidos/{id}/chofer/foto` (404 sin foto o si el chofer no va en camino), `GET|POST /yo/pedidos/{id}/cambiar-dia`, `POST /yo/pedidos/{id}/cancelar`, `GET /yo/beneficios` | App del invitado: View para leer, Edit para cambiar |
| Promociones | `GET /promociones`, `POST /promociones`, `PUT /promociones/{id}` | Promociones: View para leer, Edit para cambiar |
| Precios | `GET /precios` (con rol Invitado: sin promociones ni grupos vacíos), `POST /precios/cotizar` (el invitado sin descuentos) | Ver Responder rápido, Precios o App del invitado (política `SeesPrecios`) |
| Precios | `PUT /precios`, `POST /precios/restaurar` | Precios: Edit |
| Responder rápido | `GET /responder/llegamos?q=` | Responder rápido: View |
| App del invitado | `POST /yo/dispositivos` (cada vez que abre la app), `POST /yo/dispositivos/quitar` (al cerrar sesión; solo el dispositivo propio, 204 aunque no exista) | App del invitado: View |
| Avisos | `GET /avisos?estado=&pedidoId=` | Ver WhatsApp y metas o Pedidos (política `SeesAvisos`) |
| Avisos | `POST /avisos/{id}/mandado` | Editar WhatsApp y metas o Pedidos (política `SendsAvisos`) |
| Plantillas | `GET /plantillas`, `PUT /plantillas/{id}`, `POST /plantillas/{id}/previsualizar` | WhatsApp y metas: View para leer y previsualizar, Edit para cambiar |
| KPIs | `GET /kpis?periodo=&fecha=&rutaId=`, `GET /kpis/{clave}/detalle?periodo=&fecha=&rutaId=`, `GET /kpis/historico?semanas=&rutaId=` | KPIs: View |
| KPIs | `POST /kpis/recalcular?periodo=&fecha=&rutaId=` | KPIs: Edit |
| Metas | `GET /metas` (con la semana pasada de cada meta, total y por ruta), `POST /metas/{clave}/previsualizar` (prueba una meta en la semana pasada sin guardarla) | Ver WhatsApp y metas o KPIs (política `SeesMetas`) |
| Metas | `PUT /metas/{clave}`, `DELETE /metas/{clave}/{id}` (solo una meta que todavía no empieza; baja lógica) | WhatsApp y metas: Edit |
| Campana de oficina | `GET /avisos-oficina`, `POST /avisos-oficina/{id}/atendido`, `POST /avisos-oficina/atendidos` (`{ ids }`, hasta 100) | Ver Agendar, Pedidos, Clientes (CRM), Unidades, Rutas o Panel del día (política `SeesAvisosOficina`); los del invitado con `SeesAvisosInvitados` y las fallas con `SeesAvisosFlota` |
| Beneficios | `GET /invitados/{id}/beneficios` | Ver Agendar, Clientes (CRM), Pedidos o Promociones (política `SeesBeneficios`) |
| Beneficios | `POST /invitados/{id}/beneficios`, `POST /beneficios/{codigo}/usar` | Editar Promociones, Clientes (CRM) o Pedidos (política `UsesBeneficios`) |
| Invitados | `GET /invitados/buscar?q=`, `GET/PUT /invitados/{id}`, `POST /invitados`, `POST /invitados/{id}/direcciones`, `PUT/DELETE /invitados/{id}/direcciones/{addressId}` | Agendar: View para leer, Edit para cambiar |
| Invitados | `GET /invitados/telefono?whatsapp=&otro=&excluir=` (invitados activos con ese teléfono mientras se captura: el mismo WhatsApp impide guardar, otro teléfono igual solo avisa) | Agendar: View |
| Invitados y pedidos | `DELETE /invitados/{id}` (con sus direcciones y pedidos), `DELETE /pedidos/{id}` | Solo SuperUser y Administración (política `Administrators`, fija en código). Son baja lógica; liberan el cupo |
| Pedidos | `GET /pedidos` (`?from=&to=&invitadoId=`; sin filtros, de hoy en adelante) | Agendar: View |
| Pedidos | `GET /pedidos/tablero`, `GET /pedidos/{id}`, `GET /pedidos/{id}/fechas-entrega` | Pedidos: View |
| Pedidos | `POST /pedidos/{id}/etapa`, `/programar-entrega`, `/no-entregado`, `/comentarios` | Pedidos: Edit |
| Planta | `GET /planta/tickets?vista=` (`EnProceso` o `Listos`) | Tickets en planta: View |
| Planta | `POST /planta/tickets` (captura manual mientras no está el POS), `POST /planta/tickets/{folio}/listo`, `POST /planta/tickets/{id}/baja`, `POST /planta/comentarios` | Tickets en planta: Edit |
| Códigos postales | `GET /codigos-postales/{cp}`, `GET /codigos-postales?search=`, `GET /codigos-postales/resumen` | Sesión |
| Direcciones | `GET /direcciones/ubicar?street=&exteriorNumber=&neighborhood=&borough=&postalCode=` (pin en el mapa con OpenStreetMap) | Editar Agendar, Paradas fijas, Rutas, Operación o App del invitado (política `CapturesAddresses`); 20 por minuto por usuario |
| Códigos postales | `POST /codigos-postales/importar` (TXT oficial de Correos de México) | Solo SuperUser y Administración |
| Clientes (CRM) | `GET /invitados` (`?estatus=&ruta=&q=`), `GET /invitados/llamar-hoy`, `GET /invitados/{id}/ficha` | Clientes (CRM): View |
| Clientes (CRM) | `GET /invitados/{id}/historia` (pedidos, visitas, tickets, avisos y contactos en una lista), `GET /invitados/{id}/bitacora`, `GET /invitados/{id}/duplicados` (otros invitados activos con el mismo teléfono) | Clientes (CRM): View |
| Clientes (CRM) | `POST /invitados/{id}/contactos`, `PUT /invitados/{id}/seguimiento`, `POST /invitados/{id}/invitar-app` (invitación por WhatsApp), `POST /invitados/{id}/bloquear-app` (bloquear o devolver el acceso a la app; bloquear cierra sus sesiones) | Clientes (CRM): Edit |
| Clientes (CRM) | `POST /invitados/{id}/fusionar` (pasa un duplicado a este invitado: pedidos, direcciones, contactos, beneficios, avisos y cuenta de la app) | Solo SuperUser y Administración (política `Administrators`) |
| App del chofer | `GET /chofer/ruta?fecha=` | App del chofer: View |
| Vista del chofer | `GET /chofer/vista?ruta=&fecha=` (lo que ve el chofer de esa ruta, más su última ubicación) | Vista del chofer: View |
| App del chofer | `POST /chofer/ubicacion` (lecturas de GPS; varias juntas si no hubo señal) | App del chofer: Edit |
| Inicio | `GET /inicio` (cada bloque en `null` si el rol no ve su pantalla; ver `pantallas/oficina/inicio.md`) | Sesión |
| Panel del día | `GET /panel?fecha=` | Panel del día: View |
| Tiempo real | `GET /ubicaciones?fecha=`, `GET /rutas/dia/{id}/recorrido`, hub SignalR `/hubs/operacion` (eventos `ubicacion`, `parada` y `rutas`; token en `access_token`) | Panel del día, Rutas o Vista del chofer: View (política `SeesOperacion`) |
| Unidades | `GET /unidades` (`?includeInactive=`), `GET /unidades/{id}`, `GET /unidades/{id}/documentos/{documentoId}/archivo`, `GET /avisos-flota/reglas` | Unidades: View |
| Unidades | `POST /unidades`, `PUT /unidades/{id}`, `POST /unidades/{id}/eventos`, `POST /unidades/{id}/eventos/{eventoId}/resolver`, `POST /unidades/{id}/documentos` (multipart: PDF, JPG, PNG o WebP hasta 15 MB), `DELETE /unidades/{id}/documentos/{documentoId}`, `POST /unidades/{id}/pagos`, `PUT /unidades/{id}/pagos/{pagoId}`, `PUT /avisos-flota/reglas` | Unidades: Edit |
| Rutas | `PUT /rutas/{rutaId}/dias/{fecha}/chofer` y `/unidad` (la unidad responde 409 hasta confirmar si tiene pendientes) | Panel del día o Rutas: Edit (política `AssignsRutaDia`) |
| App del chofer | `POST /chofer/paradas/{id}/en-camino`, `POST /chofer/paradas/{id}/llegue` | App del chofer: Edit |
| App del chofer | `GET /chofer/motivos` | App del chofer: View |
| Clientes y fuentes | `GET /gerencia/clientes?periodo=&fecha=&tipo=`, `GET /gerencia/clientes/retencion`, `GET /gerencia/clientes/perdidos` | Clientes y fuentes: View |
| Clientes y fuentes | `POST /gerencia/clientes/perdidos/llamar` (a "Llamar hoy" del CRM) | Clientes y fuentes: Edit |
| Evidencias y caja | `GET /visitas?desde=&hasta=&ruta=&formaPago=&pagina=&porPagina=`, `GET /visitas/exportar` (Excel), `GET /cortes?fecha=` | Evidencias y caja: View |
| Evidencias y caja | `POST /cortes/{id}/cerrar` (monto del POS y notas; folio) | Evidencias y caja: Edit |
| Evidencias y caja | `POST /cortes/{id}/reabrir` (motivo) | Permiso especial `reabrir-cortes`: Edit |
| Evidencias y caja | `POST /rutas/dia/{id}/turno/cerrar` (oficina cierra el turno del chofer) | Permiso especial `cerrar-turnos`: Edit |
| Pedidos, Evidencias y caja | `GET /pedidos/{id}/evidencias` (galería), `GET /evidencias/{id}/archivo`, `GET /sucursal/fotos/{id}` (foto de una entrega en sucursal) | Pedidos o Evidencias y caja: View |
| Evidencias y caja | `GET /checklist/turnos?fecha=` (checklist de inicio y cierre de cada ruta del día) | Evidencias y caja: View |
| Unidades | `GET /unidades/{id}/checklists?dias=` (checklists de los turnos de la unidad) | Unidades: View |
| Evidencias y caja, Unidades | `GET /checklist/fotos/{id}` (foto de un punto del checklist) | Evidencias y caja o Unidades: View |
| Operación | `GET /checklist-chofer` (View), `POST /checklist-chofer`, `PUT /checklist-chofer/{id}` (Edit): puntos del checklist del turno | Operación |
| App del chofer | `POST /chofer/turno/iniciar` (checklist de inicio obligatorio y kilometraje), `POST /chofer/turno/cerrar` (checklist de cierre, kilometraje y declaración del corte de caja; 409 pide confirmar), `POST /chofer/turno/checklist/foto` (multipart: foto de un punto del checklist), `POST /chofer/turno/foto` (multipart: foto opcional del tablero al iniciar o cerrar; se guarda en Unidades), `POST /chofer/comida/iniciar` y `/terminar` ("Salir a comer" una vez al día y "Regresé de comer"), `POST /chofer/fallas` (multipart: falla de la unidad con foto opcional), `POST /chofer/sucursal/fotos` (multipart: foto de un pedido que entrega en sucursal o recibe de una), `POST /chofer/sucursal` (entrega en sucursal o recibe de sucursal). Llevan `localId` y `at`; un reenvío no duplica | App del chofer: Edit |
| App del chofer | `POST /chofer/evidencias` (multipart: foto JPG, PNG o WebP hasta 8 MB), `POST /chofer/evidencias/firma`, `POST /chofer/paradas/{id}/cerrar`, `POST /chofer/paradas/{id}/no-realizada`. Cada acción lleva `localId` y la hora del teléfono (`at`); un reenvío no duplica. `en-camino` y `llegue` también aceptan `localId` y `at` | App del chofer: Edit |
| Rutas | `GET /rutas/dia?fecha=` | Panel del día o Rutas: View (política `SeesOperacion`; el Panel lo usa para su mapa) |
| Rutas | `PUT /rutas/{rutaId}/dias/{fecha}/chofer`, `POST /rutas/dia/{id}/optimizar`, `POST` y `DELETE /rutas/dia/{id}/orden-sugerido` (aplicar o descartar el orden sugerido), `PATCH /paradas/{id}`, `POST /paradas` (parada de un día), `POST /viajes` (viaje de un día), `DELETE /paradas/{id}` (baja lógica) | Rutas: Edit |
| Paradas fijas | `GET /paradas-fijas` (`?tipo=&inactivas=`), `GET /paradas-fijas/{id}`, `GET /paradas-fijas/semana?fecha=` | Paradas fijas: View |
| Paradas fijas | `POST /paradas-fijas`, `PUT /paradas-fijas/{id}`, `POST /paradas-fijas/{id}/excepciones`, `DELETE /paradas-fijas/{id}/excepciones/{excepcionId}` (baja lógica), `POST /paradas-fijas/generar?fecha=` | Paradas fijas: Edit |

El motor de agenda está en `CleanCom.Domain/Agenda` (cortes y búsqueda de fecha, sin base de datos) y `CleanCom.Application/Agenda` (`AgendaService`, `ZonaLocator`). `agendar` repite el cálculo dentro de una transacción con `sp_getapplock` por ruta y fecha (`AgendaLock`), así dos personas no toman el último lugar del mismo día.

El detalle de cada endpoint (campos, respuestas y errores) está en Swagger.
