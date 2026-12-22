# Usuarios

**Ruta actual:** `/admin` · **Rol:** Administración

Usuarios internos, operadores e invitados con cuenta en la app.

## Se conserva

- Nuevo usuario: nombre completo, rol, usuario (los choferes entran con usuario corto, por ejemplo `juan.rosales`), contraseña inicial (mínimo 8 caracteres), operador vinculado o crear uno nuevo, teléfono, ruta habitual y unidad habitual.
- Lista: persona, rol, chofer vinculado, activo, cambio de contraseña.
- Operadores (choferes de la nómina): nombre, teléfono, ruta habitual, unidad habitual (la del día cuando oficina no asigna otra en el Panel del día; una unidad es habitual de un solo chofer activo), activo, con edición directa que se guarda sola.

## Mejora

- Roles: SuperUser, Administración, Gerencia, Logística, Telemarketing, Chofer y Planta, más Invitado para la app. Permisos definidos por pantalla para agregar roles después sin desarrollo.
- Si el usuario tiene correo, al darlo de alta o al restablecer su contraseña le llega por correo su usuario y la contraseña; la pantalla avisa si se envió o si hay que compartírsela (ver [Usuario y contraseña por correo](../../03-reglas-de-negocio.md#usuario-y-contraseña-por-correo)).
- La contraseña inicial se cambia en el primer acceso; nadie puede volver a verla. "¿Olvidaste tu contraseña?" manda una liga por correo (hecho, ver [Restablecer contraseña de oficina](../../03-reglas-de-negocio.md#restablecer-contraseña-de-oficina)); quien no tiene correo pide a Administración una contraseña temporal.
- Sin verificación en dos pasos: basta el correo con usuario y contraseña y "¿Olvidaste tu contraseña?".
- Bitácora de accesos y cambios.
- Sesión por turno en tabletas compartidas.

## Invitados con cuenta en la app

Dos caminos, siempre ligados a la ficha del CRM:

1. **Se registra solo:** celular + código por WhatsApp (SMS de respaldo). Si el teléfono ya existe en el CRM, se liga a esa ficha y confirma sus datos; si no, se crea un invitado nuevo con fuente "App".
2. **Oficina lo invita:** "Invitar a la app" desde la ficha manda un link por WhatsApp.

- Vista propia de invitados con app, con filtro por estado de cuenta (sin app, invitado, activa, bloqueada).
- Bloquear acceso sin borrar historial.
- Una empresa con convenio puede tener varios contactos con cuenta propia.

## Endpoints

- `POST /auth/login`, `POST /auth/renovar`, `POST /auth/cerrar`, `POST /auth/cambiar-contrasena`, `GET /auth/yo`, `POST /auth/olvide-contrasena` (siempre 204), `POST /auth/restablecer-contrasena` (`token`, `newPassword`; 204).
- `GET /usuarios?role=`, `GET /usuarios/roles`, `POST /usuarios` (responde el usuario con `credentialsEmail`: `sent` y `message`), `PUT /usuarios/{id}`, `POST /usuarios/{id}/restablecer` (contraseña temporal que se cambia al entrar; responde `{ sent, message }` del correo).
- `GET /operadores?includeInactive=`, `POST /operadores`, `PUT /operadores/{id}`, con `usualUnidadId` (409 si ya es la habitual de otro chofer activo). Mostrar la placa en la tabla pide ver Unidades.
- `GET /bitacora?entidad=&id=&usuario=&desde=&hasta=&pagina=&porPagina=` (solo SuperUser y Administración, hecho): bitácora general, pestaña Usuarios › Bitácora. `entidad`: Invitado, Address, Pedido, Ruta, Zona, KpiGoal, User, UserRole, RolePermission o Role; con `id` trae también lo que le pertenece. Ver [Bitácora de cambios](../../03-reglas-de-negocio.md#bitácora-de-cambios).
- `GET /procesos`, `POST /procesos/{id}/ejecutar`, `POST /procesos/panel` (solo SuperUser y Administración): pestaña Usuarios › Procesos, ver [Procesos](#procesos).
- `GET /invitados/cuentas?estado=` (pendiente, semana 5).

## Implementado (semana 1)

- Mientras el usuario no cambia su contraseña inicial o temporal, el token solo sirve para `/auth/cambiar-contrasena` y `/auth/yo`.
- 5 intentos fallidos bloquean la cuenta 15 minutos.
- Token de acceso de 30 minutos y de renovación de 14 días (configurables en `Jwt`). Reusar un token de renovación ya usado cierra todas las sesiones del usuario.
- Desactivar o cambiar el rol de un usuario cierra sus sesiones. Siempre debe quedar un usuario SuperUser activo.
- Solo un SuperUser da el rol SuperUser o edita, desactiva o restablece a otro SuperUser. `GET /usuarios/roles` da los roles que el usuario actual puede asignar.
- El usuario inicial (`Seed:Admin`) se crea como SuperUser. En bases anteriores, si no hay ningún SuperUser, ese usuario pasa a SuperUser al arrancar el API.
- Desde esta pantalla se asigna cualquier rol de oficina; los invitados se registran desde su app. Solo un usuario Chofer se liga a un operador.
- **Foto de un usuario:** en Editar usuario, oficina sube, cambia o quita la foto de cualquier usuario (sobre todo de los choferes, cuya foto ve el invitado cuando el chofer va en camino), con las mismas reglas que en Mi perfil. Pide Usuarios: Edit, y la regla de SuperUser (solo un SuperUser cambia la foto de otro SuperUser). El chofer también la cambia desde su app. Endpoints: `POST /usuarios/{id}/foto` (multipart, campo `file`), `GET /usuarios/{id}/foto` (Usuarios: View), `DELETE /usuarios/{id}/foto`; `GET /usuarios` trae `photoVersion`.

## Mi perfil

Pantalla de cada usuario (`/mi-perfil`, sin permiso de pantalla: basta la sesión). Se abre con la tarjeta del usuario abajo del menú; la dirección anterior `/mi-contrasena` lleva aquí.

- **Foto:** JPG, PNG o WebP. La web la recorta cuadrada al centro y la reduce a 512 px antes de subirla; el API acepta hasta 5 MB y revisa que de verdad sea imagen. Se guarda en el disco del servidor (`usuarios/{id}/`), nunca en SQL Server. Quitarla solo la desliga del perfil; el archivo se queda. La foto sale en el menú en lugar de las iniciales. La foto de un chofer es la que ve el invitado cuando el chofer va en camino.
- **Datos:** nombre completo, correo y teléfono. Usuario y rol se ven pero solo los cambia Administración en Usuarios.
- **Contraseña:** contraseña actual, nueva (mínimo 8) y confirmación.
- Endpoints: `GET /perfil`, `PUT /perfil`, `POST /perfil/foto` (multipart, campo `file`), `GET /perfil/foto`, `DELETE /perfil/foto`. `/auth/yo` trae `photoVersion`, que cambia con cada foto nueva para que el menú la recargue.
## Procesos

Pestaña Usuarios › Procesos, solo SuperUser y Administración (igual que la Bitácora). Muestra lo que el sistema hace solo, cada noche o durante el día, en hora de Ciudad de México:

| Proceso | Cuándo | Qué hace |
| --- | --- | --- |
| Estatus del CRM (`estatus-crm`) | 00:05 y al arrancar el API | Calcula el estatus de cada invitado para el día que empieza |
| Paradas fijas (`paradas-fijas`) | 00:15 y al arrancar el API | Genera las paradas fijas de los próximos días (`Fijas.DiasAnticipacion`) |
| Avisos de flota (`avisos-flota`) | 00:30 y al arrancar el API | Manda a la campana los vencimientos, pagos y servicios de las unidades que avisan hoy ([Flota](../../03-reglas-de-negocio.md#flota), punto 9) |
| KPIs (`kpis`) | 1:00 | Calcula y guarda los KPIs de la semana, el mes y el trimestre abiertos; al cerrar cada periodo, avisa por correo al responsable de cada indicador que cerró en rojo |
| Revisar turnos (`revisar-turnos`) | Cada 5 minutos y al arrancar el API | Avisa por correo y en la campana si un chofer no hizo su checklist de inicio o de cierre de turno, o le faltan fotos ([Checklist del turno](../../03-reglas-de-negocio.md#checklist-del-turno)). Un aviso por turno y momento |
| Resumen de flota (`resumen-flota`) | Cada 15 minutos y al arrancar el API | El día y la hora de `Flota.ResumenDia` y `Flota.ResumenHora` (lunes 7:00) manda por correo lo que ya venció o vence en 30 días en las unidades ([Flota](../../03-reglas-de-negocio.md#flota), punto 12). Una vez ese día por destinatario |
| Optimizar rutas (`optimizar-rutas`) | Cada 2 minutos y al arrancar el API | Reacomoda las rutas que aún no inician cuando les agregan o quitan paradas; a la hora de `Ruta.OptimizacionHora` (7:00) optimiza las del día y avisa en la campana; con el turno iniciado solo sugiere a Logística un nuevo orden ([Rutas y optimización](../../03-reglas-de-negocio.md#rutas-y-optimización), regla 5) |

- Por cada proceso: cuándo corrió la última vez, cómo terminó (Terminó bien, Falló, Por reintentar, Corriendo, En espera), y cuándo toca la siguiente. La lista se actualiza sola cada 10 segundos.
- **Ejecutar ahora** lo pone en fila al momento, por ejemplo después de corregir lo que lo hizo fallar. Todos se pueden repetir sin duplicar nada.
- Un proceso que falla se reintenta solo hasta 3 veces. Dos corridas del mismo proceso nunca se enciman.
- **Abrir panel de procesos** abre en otra pestaña el panel de Hangfire, con el detalle de cada ejecución y el error completo. La web pide al API una liga de un minuto (`POST /procesos/panel`); al abrirla, el API la cambia por una cookie que solo sirve para el panel, dura 30 minutos y se revisa contra la base en cada petición: un usuario desactivado o que cambia de rol lo pierde al momento.
- Endpoints: `GET /procesos`, `POST /procesos/{id}/ejecutar` (409 si el API todavía no programó los procesos), `POST /procesos/panel`.

## Roles y permisos

Pantalla propia del menú, en Administración (`/roles-y-permisos`, permiso `roles-y-permisos`). De inicio solo SuperUser la tiene; Administración no.

- Lista de roles con cuántos usuarios tiene cada uno. Invitado no aparece porque solo usa su app.
- Para el rol elegido, cada pantalla tiene **Sin acceso**, **Ver** o **Editar**, agrupadas como en el menú lateral, con atajo "Todo" por grupo. Incluye las apps del chofer y del invitado.
- Vista previa de cómo queda el menú del rol.
- Los cambios aplican en la siguiente petición de sus usuarios, sin volver a iniciar sesión. La web actualiza el menú al regresar a la pestaña y cada minuto.
- **SuperUser** siempre ve y edita todas las pantallas de oficina, para que el sistema nunca se quede sin quien lo administre; sus permisos no se cambian. **Administración** arranca con todas menos Roles y permisos, y sí se puede ajustar.
- **Permisos especiales** (semana 7): acciones que no son una pantalla y se dan por rol con **Sin acceso** o **Permitido**: "Reabrir un corte de caja cerrado" (`reabrir-cortes`) y "Cerrar el turno de un chofer desde oficina" (`cerrar-turnos`). Arrancan permitidas para Administración (y SuperUser siempre las tiene); no aparecen en el menú.
- **Pantallas agregadas después** (Responder rápido y Precios): como sus permisos no van en la siembra de la base, el API los da al arrancar a los roles del sistema mientras **ningún** rol tenga permiso de esa pantalla. Responder rápido: Administración, Logística y Telemarketing editan, Gerencia ve. Precios: Administración edita, Gerencia y Telemarketing ven. Después se ajustan aquí como cualquier otra.
- **Nuevo rol**: se escribe el nombre (por ejemplo "Atención a clientes") y arranca sin acceso. La clave guardada se deriva del nombre sin acentos ni espacios (`AtencionAClientes`).
- Los roles creados por la oficina se renombran (solo cambia el nombre visible) y se borran si no tienen usuarios. Los roles del sistema no se renombran ni se borran.

Endpoints: `GET /roles`, `GET /roles/pantallas`, `POST /roles`, `PUT /roles/{id}`, `PUT /roles/{id}/permisos`, `DELETE /roles/{id}`.
