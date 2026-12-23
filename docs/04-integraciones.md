# Integraciones

Cada integración vive en `CleanCom.Infrastructure` detrás de una interfaz, para poder cambiar de proveedor y para simularla en pruebas. Las llaves van en variables de entorno.

## Google Maps Platform

| Servicio | Uso | Dónde |
| --- | --- | --- |
| Places Autocomplete | Capturar direcciones (oficina y app del invitado) | Web y app invitado |
| Geocoding | Coordenadas, colonia y CP de una dirección; limpieza en la migración | API |
| Maps JavaScript API | Panel del día, Rutas, ficha | Web |
| Maps SDK (vía `react-native-maps`) | Ruta del chofer, seguimiento del invitado | Apps |
| Routes API (Compute Routes) | Tiempos con tráfico, regreso estimado, trazo por calles | API |
| Route Optimization API (`optimizeTours`, un vehículo) | Orden de paradas con ventanas, viajes encadenados, comida, inicio y fin en la base | API |

- **Routes API y Route Optimization son opcionales** (etapa 3, solo si se solicitan). La primera versión usa el motor de rutas libre (ver abajo).
- Se optimiza **una ruta a la vez** (SKU Single Vehicle Routing, el más barato).
- Restricciones que se envían: ventanas por turno u hora específica, duración de servicio por tipo de parada, pasos de viaje en orden, posiciones fijas, comida como pausa, regreso máximo.
- Navegación del chofer: se abre Google Maps o Waze con un deep link; no se usa la Navigation SDK.
- Poner tope de gasto mensual y alertas de facturación en Google Cloud.

### Cuenta y llaves

- **Proyecto `cleancom`** de Google Cloud (organización 7clean.mx), con facturación y un presupuesto de solo alertas `CleanCom Maps`: 20 USD al mes, aviso al 50, 90 y 100 %.
- **Hoy solo se usa Maps SDK for Android**, para que `react-native-maps` dibuje el mapa en las apps instaladas en Android (en iPhone usa Apple Maps; Expo Go trae su propia llave). La web y el API siguen con OpenStreetMap (ver abajo).
- **Llave `CleanCom Android Maps`**: restringida solo a Maps SDK for Android. Falta restringirla a las apps de Android (`mx.cleancom.chofer` y `mx.cleancom.invitado`, cada una con la SHA-1 de su firma en EAS y, al publicar, la de la firma de Google Play).
- La llave no va en git: `app.config.ts` de cada app la toma de `GOOGLE_MAPS_ANDROID_API_KEY`, en `.env` en local y como variable de EAS al compilar (`eas env:create --name GOOGLE_MAPS_ANDROID_API_KEY --value <llave> --visibility sensitive`). Sin ella, la app instalada en Android muestra el mapa en blanco.

### Motor de rutas

Los tiempos de traslado y el orden de Optimizar salen del motor elegido en la sección `Routing` del API (`ITravelTimeProvider`, `IRouteOptimizer`; ver `docs/03-reglas-de-negocio.md`, Rutas y optimización):

| Pieza | Primera versión | Opcional |
| --- | --- | --- |
| Tiempos por calle | GraphHopper con el mapa de OpenStreetMap, en el mismo servidor (`deploy/graphhopper`) | Google Routes API |
| Orden de paradas | Optimizador propio | VROOM o Google Route Optimization |

Si el motor falla, el API usa la línea recta y el optimizador propio, y la ruta lo avisa.

### Mientras no estén las llaves: OpenStreetMap

- **Mapa de la dirección** (Agendar: capturar o agregar dirección; pasos de Paradas fijas y "Agregar viaje" en Rutas; Lugares en Operación): Leaflet con el mapa de OpenStreetMap y un pin que se arrastra al lugar. Sin llaves ni costo. Componente `AddressLocation` en la web.
- **Permiso:** `GET /direcciones/ubicar` pide editar cualquiera de las pantallas que capturan direcciones (Agendar, Paradas fijas, Rutas u Operación), con la política `CapturesAddresses`.
- **Geocoding:** `GET /direcciones/ubicar` usa `IGeocoder`, hoy `NominatimGeocoder` (Nominatim de OpenStreetMap). Prueba de lo más preciso a lo menos (calle y número, calle, colonia, código postal) y responde qué tan preciso fue. Respeta la política de uso de Nominatim: máximo una petición por segundo, `User-Agent` propio (`Geocoding:UserAgent`) y resultados en caché (7 días; 1 hora si no encontró nada). Si no responde, la oficina coloca el pin a mano.
- Al conectar Google se cambia `NominatimGeocoder` por uno de Google Geocoding sin tocar la pantalla; el mapa puede pasar a Maps JavaScript API.

## WhatsApp (Cloud API de Meta)

- Conexión directa con la Cloud API (sin intermediario). Requiere número nuevo, cuenta de Meta Business verificada y plantillas aprobadas. Ver [08-costos.md](08-costos.md).
- Plantillas actuales: `cleancom_cita_agendada`, `cleancom_chofer_en_camino`, `cleancom_prendas_en_proceso` (inactiva), `cleancom_entrega_confirmada`, más las que falten por evento.
- Webhook para estados (enviado, entregado, leído, fallido) y mensajes entrantes (bandeja de respuestas y bajas con "BAJA").
- Respuestas libres solo dentro de la ventana de 24 horas que abre el invitado al escribir.
- Plantillas de marketing separadas de las de utilidad.
- Respaldo: si el envío falla o la cuenta no está conectada, el mensaje queda "para mandar a mano" con botón para abrir WhatsApp Web, como hoy.
- **Hoy (modo de prueba):** los avisos se registran en la tabla `avisos` (bandeja de salida) y `AvisosJob` los procesa cada 10 segundos con un `IAvisoSender` por canal. Mientras no haya cuenta de Meta, `TestWhatsAppSender` deja cada WhatsApp "Por mandar a mano" (liga `https://wa.me/52…?text=…`). Al conectar la Cloud API se registra el remitente real en lugar del de prueba; plantillas, eventos y pantallas no cambian.

## Código de verificación (registro del invitado)

1. Canal principal: plantilla de autenticación de WhatsApp.
2. Respaldo: SMS con **Twilio Programmable SMS** si el invitado no tiene WhatsApp o el código no llega en 60 segundos.
3. El código lo genera y valida el API (6 dígitos, 10 minutos de vigencia, máximo 5 intentos, límite de envíos por número y por hora).
4. El proveedor de SMS es configurable.
5. **Hoy:** mientras no está WhatsApp, el código va por SMS con Twilio (`TwilioSmsSender`, Programmable Messaging) al `+52` del invitado: "Tu código de CleanCom es 123456. Vence en 10 minutos. No lo compartas con nadie." Se activa con `Sms__Twilio__AccountSid`, `Sms__Twilio__AuthToken` (secreto: variable de entorno o `dotnet user-secrets`) y `Sms__Twilio__From` (el número de Twilio, `+1…`). Si Twilio lo rechaza, la app muestra "No pudimos enviarte el código por SMS…" y el detalle queda en el log. Sin Twilio: en desarrollo (`AccessCodes:LogToConsole`) el código se escribe en el log; fuera de desarrollo el acceso con celular dice que todavía no está disponible.
6. **En desarrollo** el SMS viene apagado (`Sms:Twilio:Enabled=false` en `appsettings.Development.json`) para no gastar mensajes: el código sale en el log aunque estén las credenciales. Para probar el SMS: `dotnet user-secrets set "Sms:Twilio:Enabled" "true"` y reiniciar el API; para apagarlo otra vez, `dotnet user-secrets remove "Sms:Twilio:Enabled"`. Encendido, el código va por SMS y también al log; si el SMS falla (por ejemplo, un número no verificado en una cuenta de prueba) se puede entrar con el del log.
7. **Cuenta de prueba (hoy):** número `+1 737 221 2163`; solo manda a números verificados (Verified Caller IDs), con México activado en Geo permissions, y los mensajes llevan "Sent from your Twilio trial account".

## Notificaciones push

- Expo Notifications (FCM para Android, APNs para iOS).
- El API guarda el token de cada dispositivo por usuario.
- **Hoy:** la app del invitado pide permiso de notificaciones al entrar con sesión y manda su token Expo a `POST /yo/dispositivos` cada vez que abre (tabla `dispositivos_push`); con un dispositivo, sus avisos van por push. Al cerrar sesión la app lo quita con `POST /yo/dispositivos/quitar` (baja lógica, solo el dispositivo propio); eliminar la cuenta quita todos.
- **Envío:** con `Push__Expo__Enabled=true` el API manda por el servicio de push de Expo (`ExpoPushSender`, hasta 100 por petición); si no, `TestPushSender` solo registra el aviso como "Simulado". El aviso cuenta como enviado si llegó a un dispositivo; si Expo dice que la app ya no está instalada (`DeviceNotRegistered`), ese dispositivo se da de baja. `Push__Expo__AccessToken` solo hace falta si se activa "enhanced push security" en Expo (secreto: variable de entorno o `dotnet user-secrets`).
- **Al tocar el aviso** la app abre el pedido (`pedidoId` en los datos de la notificación). En Android el canal se llama "Avisos de tus pedidos" (`avisos`).
- **Proyecto de EAS** (hoy de pruebas, cuenta `backend7cleans-team`, `extra.eas.projectId` en `app.json`; se transfiere a la cuenta de CleanCom desde Expo). Las llaves viven en EAS, no en el API: la de la cuenta de servicio de Firebase (FCM V1) para Android, subida con `eas credentials`, y la de APNs de Apple para iPhone (pendiente, con la cuenta de Apple Developer).
- **`google-services.json`** (Firebase, Android) no va en git: en local va junto a `app.json` y en EAS Build se sube como variable de archivo `GOOGLE_SERVICES_JSON` (`eas env:create --name GOOGLE_SERVICES_JSON --type file --value ./google-services.json --visibility secret`); `app.config.ts` lo toma de ahí.
- **Para probar:** una compilación de desarrollo (`eas build --profile development --platform android`) en un Android real; en Expo Go para Android no hay push (la app funciona igual, sin avisos).
- Oficina recibe avisos en la web con una campana (SignalR) y, opcionalmente, notificaciones del navegador.

## Correo

- Servicio transaccional (Azure Communication Services Email o SendGrid) para avisos de flota, resúmenes y restablecimiento de contraseña.
- Dominio propio con SPF y DKIM configurados.
- **Hoy:** el API manda correo por SMTP (`IEmailSender`), así que sirve cualquier proveedor que lo tenga: SendGrid, Amazon SES, Azure Communication Services, Microsoft 365 o Google Workspace. Se configura con `Email__Smtp__Host`, `Port`, `EnableSsl`, `User`, `Password`, `From` y `FromName` (ver `src/api/.env.example`). La contraseña va en variable de entorno o `dotnet user-secrets`. Sin `Host` ni `From`, el correo queda en modo de prueba: se escribe en el log y no sale.
- **Diseño:** cada correo sale en texto simple y en HTML con el diseño de cleancom.mx: logo arriba, el texto, un botón para la liga principal (por ejemplo "Crear contraseña nueva") y al final el banner azul con el lema y el pie azul marino con WhatsApp y correo de contacto (`Correo.Pie*` en Configuración; uno vacío no sale). El logo va dentro del correo (imagen adjunta en línea), así se ve aunque el cliente bloquee imágenes externas. La plantilla está en `EmailLayout`; para verla en el navegador, `CLEANCOM_EMAIL_PREVIEW=C:/temp/correo.html dotnet test --filter EmailLayoutTests` escribe ejemplos.
- El primer correo que usa el canal es el aviso de [checklist del turno](03-reglas-de-negocio.md#checklist-del-turno) faltante, a los destinatarios de `Checklist.CorreosAviso`.
- **Avisos de flota:** cada noche (00:30), un correo por destinatario con los vencimientos, pagos y servicios que avisan hoy ([Flota](03-reglas-de-negocio.md#flota), punto 10). Los destinatarios son los de cada regla en Unidades › Reglas de aviso (correos o roles). La falla que reporta un chofer desde su app sale al momento a los destinatarios de la regla Falla (punto 11). Cada semana (lunes 7:00, configurable) sale el resumen de lo que vence en 30 días (punto 12).
- **KPIs en rojo:** al cerrar una semana, mes o trimestre, el proceso de KPIs (1:00) avisa al responsable de cada meta que cerró en rojo ([KPIs](03-reglas-de-negocio.md#kpis), punto 11).
- **Usuario y contraseña:** al dar de alta un usuario con correo, o al asignarle una contraseña temporal en Usuarios, le llega su usuario y la contraseña con el botón "Entrar a CleanCom" (`Web__Url`); a un chofer se le indica la app del chofer ([reglas](03-reglas-de-negocio.md#usuario-y-contraseña-por-correo)). La pantalla dice a oficina si salió o si debe compartírsela.
- **Restablecer contraseña de oficina:** "¿Olvidaste tu contraseña?" manda una liga a `Web__Url` + `/restablecer-contrasena?token=…` ([reglas](03-reglas-de-negocio.md#restablecer-contraseña-de-oficina)). Sin `Web__Url` la liga sale sin dirección (y queda un aviso en el log); en desarrollo es `http://localhost:5173`. En modo de prueba el correo, con la liga, se escribe en el log.

## POS

- Fuente oficial de tickets, cobros y facturación.
- Hoy los tickets ya llegan del POS al sistema actual. **Pendiente:** confirmar el sistema y el mecanismo (API, base de datos o archivo). Ver [09-pendientes.md](09-pendientes.md). Mientras tanto, planta los captura a mano en Tickets en planta (`POST /planta/tickets`); la tabla `tickets` ya distingue el origen (`Manual` o `Pos`).
- Lo que el API necesita recibir: tickets (folio, invitado o pedido, línea de servicio, prendas, monto, fecha), pagos (forma, monto, fecha) y facturación por periodo.
- Diseño: un `IProveedorPos` con un proceso de Hangfire que sincroniza cada pocos minutos, guarda la última marca de tiempo leída y no duplica tickets (folio único).
- Fase 2: el POS lee el código de cada beneficio para registrar canjes.

## BigQuery (fase 2)

Copia nocturna de tablas de hechos (pedidos, visitas, mensajes, valores de KPIs) para cruzar con HubSpot, pauta y nómina, y para costo por fuente.

## Correos de México (catálogo de códigos postales)

- Fuente: correosdemexico.gob.mx › Consulta de códigos postales › Exportar, formato TXT (ISO-8859-1, campos separados por `|`), por estado o de todo el país.
- Se importa desde Operación › Códigos postales (`POST /codigos-postales/importar`). Volver a importar actualiza y da de baja lo que ya no venga; importar el mismo archivo dos veces no cambia nada.
- Términos: gratuito para uso particular; no se permite comercializarlo ni distribuirlo a terceros. Por eso el archivo no va en el repositorio ni en migraciones, y las pruebas usan filas inventadas.
- Uso: llenar colonia y alcaldía al capturar direcciones y validar CP. No decide la zona: eso es la tabla de cobertura y los polígonos.
