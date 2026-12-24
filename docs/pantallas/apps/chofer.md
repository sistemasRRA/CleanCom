# App del chofer

**Plataforma:** Expo (React Native), **responsiva**: tableta y celular, Android y iOS desde el mismo código. **Rol:** Chofer.

## Diseño responsivo

Cada pantalla se decide con `useLayout()` de `src/mobile/shared` (`isTablet`, `landscape`, `gutter`), nunca con medidas fijas.

| Elemento | Tableta horizontal | Celular o vertical |
| --- | --- | --- |
| Ruta del día | Lista (40 %) y mapa lado a lado | Pestañas Lista / Mapa, o mapa con la lista en un panel deslizable |
| Detalle de la parada | Junto a la lista | Pantalla propia |
| Firma del invitado | En la misma pantalla | Pantalla completa en horizontal |
| Barra superior | Logo completo | Logo corto |

- Botones con la medida mínima `touch`, sin tablas anchas.
- Cada pantalla se revisa en un celular chico (iPhone SE o equivalente) y en una tableta.

**Estado (semana 7, hecho):** en tableta horizontal, la lista (40 %, con su propio scroll, junto con el turno) y el mapa fijo a la derecha. En celular o vertical, pestañas Lista / Mapa; la lista no se desmonta al ver el mapa, así que no se pierde el día ni la cola sin señal. "Ver en el mapa" en una parada la centra y la abre en el mapa (en celular cambia a Mapa); tocar un pin resalta su parada en la lista. El detalle de la parada vive en su tarjeta de la lista (tableta y celular) y, sobre el mapa, la tarjeta del pin con "Cómo llegar". La firma: en tableta, en el mismo formulario de cerrar visita; en celular, "Firmar" la abre a pantalla completa, que se puede girar a horizontal (si se gira a media firma, se borra para volver a firmar sin deformarse). Falta revisarlo en un celular chico y en las tabletas reales.

## Flujo del turno

1. **Inicio de turno:** inicia sesión con su usuario (sesión por turno en tabletas compartidas), ve su ruta y unidad del día, hace el checklist de inicio de la unidad con sus fotos (sin él no puede iniciar) y registra el kilometraje inicial. Aviso si la unidad tiene documentos vencidos o falla abierta.
2. **Ruta del día:** lista ordenada y mapa con hora estimada, turno, tipo de parada (recolección, entrega, convenio, insumos, traspaso), paso de viaje, notas y beneficios del invitado. Los cambios de oficina llegan por notificación y la ruta se actualiza.
3. **En camino:** abre Google Maps o Waze y avisa al invitado con su hora estimada y liga de seguimiento.
4. **Llegué:** registra la hora real; se sugiere al entrar al radio de 300 m.
5. **Cerrar la visita** según el tipo:
    - Recolección: prendas aproximadas, foto, notas, beneficios usados. Si el invitado eligió prendas al agendar, el chofer marca lo que recibió de cada una (piezas con + y −; kilos "Recibido" o "No se recibió"); una diferencia llega a oficina ([Prendas del pedido](../../03-reglas-de-negocio.md#prendas-del-pedido), punto 6). La parada muestra los beneficios que el invitado apartó (nombre, mecánica, condición y código); quedan usados al cerrar la recolección (hecho, semana 6).
    - Entrega: foto, firma del invitado (opcional), el total a cobrar de la lista de Precios y el pago: una o varias formas de pago con su monto (obligatorio en la entrega de un pedido).
    - Traspaso o insumos: confirmar lo cargado o entregado.
    - No realizada: motivo de catálogo (la lista de recolecciones o la de entregas, según la visita) y foto; el pedido se reprograma y se avisa a oficina.
6. **Sucursal (hecho):** con el turno abierto, la tarjeta "Sucursal" dice cuántos pedidos tiene por entregar en sucursal y por recibir de una. En "Entregar o recibir" elige la sucursal (Leones, una bodega o una tienda) y registra pedido por pedido, con foto de cómo lo entrega o lo recibe y notas opcionales. Funciona sin señal. Sin registrar que recibió un pedido no puede cerrar su entrega como realizada, y sin dejar en sucursal lo que recolectó ese día no puede cerrar su turno. Ver [Entregas en sucursal](../../03-reglas-de-negocio.md#entregas-en-sucursal).
7. **Comida (semana 7, hecho):** "Salir a comer" y "Regresé de comer" en la tarjeta del turno; una vez al día, con el turno abierto y sin una visita en curso. Al regresar, las paradas pendientes se calculan de nuevo desde esa hora. Si sale "en camino" o cierra el turno sin marcar el regreso, la comida termina ahí. Funciona sin señal. Ver [Comida del chofer](../../03-reglas-de-negocio.md#comida-del-chofer).
8. **Fin de turno:** regreso a Leones, checklist de cierre con sus fotos, kilometraje final y declaración de cobros de referencia para el corte de caja.

## Otras funciones

- Reportar falla de la unidad con foto y gravedad.
- Solicitar a oficina un cambio de orden (el chofer no reordena; si `Visita.OrdenObligatorio` está activo, cierra las paradas en el orden asignado).
- Llamar o escribir al invitado desde la parada.
- **Mi foto:** botón en la barra superior. El chofer toma su foto con la cámara frontal o la elige de la galería (recortada cuadrada en el teléfono), o la quita (`POST|DELETE /perfil/foto`). Es la que ve el invitado, con su nombre y la placa de la unidad, cuando va en camino; oficina también la puede poner en Usuarios. Necesita señal: no entra a la cola sin conexión.

## Requisitos técnicos

- **Sin señal:** cada acción (estado, foto, firma, kilometraje) se guarda en SQLite con un `IdLocal` y se sincroniza al recuperar conexión; el API no duplica reenvíos.
- **Ubicación en segundo plano solo durante el turno**, cada 30 a 60 segundos; se detiene al cerrar el turno. Texto de permiso claro para la revisión de las tiendas.
- **Fotos comprimidas** en el dispositivo antes de subir.
- **Botones grandes y pocos pasos:** cerrar una visita en menos de un minuto.
- Foto obligatoria según configuración.

## Endpoints

- **Turno** (semana 7, hecho). Reglas en [Turno del chofer](../../03-reglas-de-negocio.md#turno-del-chofer). `GET /chofer/ruta` trae `shift`: inicio y fin con su kilometraje, la unidad del día (la que oficina asignó o, sin ella, la habitual del chofer) con sus avisos (fuera de servicio, falla abierta, documentos vencidos), lo que anotó en las visitas por forma de pago, lo que declaró al cerrar y cuántas paradas siguen abiertas. En la app, una tarjeta arriba de la ruta de hoy dice "Inicio de turno", "Turno en curso" o "Turno cerrado". El turno es obligatorio: sin iniciarlo, la app no muestra "En camino", "Llegué" ni "Cerrar visita" y el API los rechaza; después de cerrarlo tampoco. El GPS se manda solo durante el turno.
    - `POST /chofer/turno/iniciar` `{ km, confirm, localId, at, checklist: [{ itemId, result, comment }] }`: el checklist de inicio y el kilometraje inicial de la unidad del día: la que oficina asignó o, sin ella, la habitual del chofer, que queda fija en el día (sin ninguna responde 400). Menor al de la unidad se rechaza; más de `Unidad.KmMaximoPorTurno` arriba responde 409 y la app pide confirmar. Sin todos los puntos activos del inicio responde 400 con lo que falta.
    - `POST /chofer/turno/cerrar` `{ km, declared: [{ formaPagoId, amount }], notes, confirm, localId, at, checklist }`: checklist de cierre, kilometraje final y lo cobrado por forma de pago para el corte de caja (las activas, que llegan en `formasPago` de `GET /chofer/ruta`, y una inactiva solo si la anotó en sus visitas). Un turno largo o paradas sin cerrar responden 409 con un solo mensaje y la app pide confirmar.
    - Las dos acciones y la falla van por la cola sin señal, como las de las paradas.
    - La pausa de comida (semana 7, hecho; ver abajo).
    - **Checklist del turno** (hecho). Reglas en [Checklist del turno](../../03-reglas-de-negocio.md#checklist-del-turno). `shift` trae `checklistItems` (los puntos activos, que la app guarda para trabajar sin señal), `startChecklist` y `endChecklist` (lo contestado y qué fotos llegaron). En "Iniciar turno" y "Cerrar turno" la app muestra cada punto con Bien o Con problemas, comentario (obligatorio con problemas) y el botón de foto (cámara trasera, o frontal para la selfie; nunca de la galería). El botón se activa con el checklist completo.
    - `POST /chofer/turno/checklist/foto` (multipart): `Moment` (Inicio o Fin), `ItemId`, `LocalId`, `At` y `File`. La foto de un punto, después de la acción del turno y por la cola sin señal. Un reenvío no se guarda dos veces; otra foto del mismo punto reemplaza la anterior.
- **Entregas en sucursal** (hecho). Reglas en [Entregas en sucursal](../../03-reglas-de-negocio.md#entregas-en-sucursal). `GET /chofer/ruta` trae, solo hoy, `sucursal`: si la foto es obligatoria (`Sucursal.FotoObligatoria`), las sucursales (`lugares`), los pedidos que trae para dejar en sucursal (`entregar`), los de sus entregas de hoy que no trae (`recibir`) y lo registrado hoy (`hechas`). Cada pedido trae invitado, dirección, prendas, líneas de servicio y cuántas fotos llegaron.
    - `POST /chofer/sucursal/fotos` (multipart): `PedidoId`, `Kind` (EntregaEnSucursal o RecibeDeSucursal), `LocalId`, `TakenAt`, `Lat`, `Lng` y `File` (JPG, PNG o WebP hasta 8 MB). Antes de registrar; un reenvío no se guarda dos veces.
    - `POST /chofer/sucursal`: `pedidoId`, `kind`, `lugarId`, `notes`, `localId`, `at`, `lat`, `lng`. Responde la ruta con el mensaje "Pedido 12 entregado en Leones." y lo deja en el historial del pedido.
- `GET /chofer/ruta?fecha=` (semana 2, hecho): paradas activas de la ruta del chofer en el día (hoy en CDMX si no se manda). El chofer es el operador ligado al usuario; la ruta es la `RutaDia` que oficina le asignó ese día o, si no hay, la de su ruta habitual (salvo que oficina haya dado ese día a otro operador). Cada parada trae orden, tipo, turno, hora específica, prioridad, invitado, teléfono, dirección, referencias, zona, coordenadas, prendas, líneas de servicio y notas (una recolección también trae `prendas`: las elegidas de la lista de Precios al agendar, como "3 × Camisa / blusa"; la tarjeta las muestra como "Prendas: …"); las paradas fijas traen su nombre (y el del lugar), qué se hace y, si son parte de una vuelta, "Traspaso K · paso 2 de 3". Orden provisional hasta la optimización: las fijadas como primera, luego mañana, tarde y cualquier hora (el fin de la mañana sale de `Turno.Manana`), las fijadas como última al final, y los pasos de una vuelta seguidos y en orden. Sin operador, sin ruta o en día inhábil responde con un aviso en `notice`. Permiso: App del chofer.
- `POST /chofer/paradas/{id}/en-camino` (semana 3, hecho): solo en la ruta de hoy, en el orden asignado si `Visita.OrdenObligatorio` está activo y una a la vez. La app pregunta Google Maps o Waze y abre la navegación. El aviso al invitado llega con las notificaciones (semana 6).
- `POST /chofer/paradas/{id}/llegue` (semana 3, hecho): hora real y ubicación del teléfono. Más lejos que `Gps.ToleranciaMetros` responde 409 y la app pide confirmar; confirmada, queda marcada "fuera de radio" para oficina (en Rutas). Sin permiso de ubicación o sin coordenadas de la parada se registra sin distancia. Se puede marcar llegada sin haber marcado en camino. Mientras va en camino, la app mide la distancia (solo con la app abierta) y resalta "Llegué" al entrar al radio.
- `GET /chofer/ruta` trae además la hora estimada de cada parada (la misma de Rutas), la siguiente parada, si el orden es obligatorio y la tolerancia.
- **Cerrar la visita** (semana 4, hecho). Botón "Cerrar visita" en la parada en camino o en sitio (o directo desde una pendiente que ya le toca). Pantalla con "Se realizó" o "No se realizó":
    - `POST /chofer/evidencias` (multipart): foto con la cámara, comprimida en el teléfono (calidad 50 %), con ubicación y distancia a la parada. JPG, PNG o WebP hasta 8 MB; el API revisa que de verdad sea imagen. Se guarda en disco (`Archivos:Ruta`).
    - `POST /chofer/evidencias/firma`: la firma con el dedo en la entrega; la app manda solo los trazos y el API dibuja un SVG.
    - `POST /chofer/paradas/{id}/cerrar`: recolección con prendas (obligatorias si es de un pedido) y, si el pedido tiene prendas elegidas, `prendas: [{ id, quantity }]` con lo recibido de cada una (las prendas llegan en la parada de `GET /chofer/ruta` con `id`, `quantity`, `unit` y `text`) → pedido Recolectado y sus prendas actualizadas; entrega con firma opcional y `payments: [{ formaPagoId, amount }]` (formas de `formasPago` de la ruta, activas, cada una una vez; obligatorio si es de un pedido no cobrado en su recolección; la parada trae `payment` (`None`, `Optional` o `Required`), `chargeTotal`, lo que falta por cobrar, y `paidBefore`, lo cobrado en la recolección). Traspasos e insumos no llevan cobro; la recolección de un pedido acepta un cobro anticipado opcional → pedido Entregado, con el aviso "Cobro distinto" si no coincide con el total; traslado, convenio o insumos solo confirma. Notas opcionales.
    - `POST /chofer/paradas/{id}/no-realizada`: motivo de catálogo o escrito, y foto. Los motivos llegan en cada parada de `GET /chofer/ruta` (`motivos`: los activos de "Recolección no realizada" en una recolección y de "Entrega no realizada" en las demás visitas), así que están también sin señal; un motivo de la otra lista se rechaza. Entrega → intento fallido y reprogramada; recolección → reprogramada; parada fija → solo queda no realizada.
    - Foto obligatoria según `Visita.FotoObligatoria`, en toda visita. Cada acción lleva `localId`: si la app reenvía (sin señal), el API responde lo mismo sin duplicar.
    - En oficina, la ficha del pedido muestra cuándo se cerró, prendas, notas o motivo, pago y las fotos y la firma (`GET /evidencias/{id}/archivo`).
- **Sin señal** (semana 4, hecho): cada acción (en camino, llegué, foto, firma, cerrar, no realizada) se guarda en SQLite con su `localId` y la hora del teléfono, y se envía en orden. Con señal, la app espera la respuesta y muestra el error del API ahí mismo. Sin señal, la acción queda en la cola, la pantalla la muestra como hecha y se envía sola cada 20 s, al volver a la app o con "Enviar ahora". Las fotos pendientes se copian a los documentos de la app hasta enviarse. La última ruta se guarda y se muestra con el aviso "Sin señal: ves la ruta guardada a las …". Si el API rechaza una acción que esperaba (por ejemplo, otro chofer ya tiene la ruta), se muestra "No se guardó …" con el motivo. La cola es por usuario (tabletas compartidas). No hace falta un `POST /chofer/sincronizar`: cada endpoint acepta el reenvío sin duplicar y la hora del teléfono (`at`, nunca futura ni antes del día de la visita).
- **Mapa de la ruta** (hecho): las paradas del mismo día que la lista, numeradas en el orden del API y unidas en ese orden con línea recta (el trazo real llega con la optimización de Google). La siguiente se ve más grande; las cerradas, con palomita o tache. Al tocar una se ve su estado, hora estimada, dirección y "Cómo llegar". El punto azul es el chofer. Apple Maps en iPhone y Google Maps en Android (`react-native-maps`); avisa cuántas paradas no tienen ubicación.
- `POST /chofer/ubicacion` (semana 5, API hecho): `{ readings: [{ lat, lng, at, accuracyMeters }] }`, una lista para mandar juntas las que se guardaron sin señal. Responde `{ accepted, notice }`; sin ruta ese día no se guarda. Reglas en [GPS del chofer](../../03-reglas-de-negocio.md#gps-del-chofer). La app (semana 5, hecho) lee la ubicación cada 45 s o 50 m, también en segundo plano (en Android con su notificación fija "Compartiendo tu ubicación…"), desde que inicia el turno hasta que lo cierra. Se detiene al cerrar el turno o al cerrar sesión. Sin señal las lecturas esperan en SQLite (hasta 3000) y se mandan en grupos de 300. Pide permiso de ubicación "Siempre"; con solo "Mientras se usa" funciona con la app abierta y lo avisa en pantalla.
- `POST /chofer/comida/iniciar`, `POST /chofer/comida/terminar` `{ localId, at }` (semana 7, hecho): la comida; un reenvío sin señal no se guarda dos veces. El turno (`shift`) trae `lunchStartedAt` y `lunchEndedAt`.
- `POST /chofer/turno/foto` (semana 7; multipart): la foto opcional del tablero, antes del checklist. La app ya no la usa; el endpoint sigue para las fotos que una versión anterior de la app tenga en su cola. El turno trae `startPhoto` y `endPhoto`.
- `POST /chofer/fallas` (semana 7, hecho; multipart): `Description`, `Severity` (Baja, Media, Alta), `LocalId`, `At` y `File` opcional (foto JPG, PNG o WebP hasta 8 MB, comprimida en el teléfono). Es sobre la unidad de la ruta del chofer ese día; sin unidad responde 400. Queda como falla abierta en la bitácora de la unidad, con "(reportó …)" al final de la descripción, y la foto como documento "Foto de una falla". Botón "Reportar falla" en la tarjeta del turno mientras haya unidad y el turno no esté cerrado. Oficina la ve al momento en la campana del menú (quien ve Unidades, Rutas o Panel del día), con liga a la unidad, y por correo a los destinatarios de la regla Falla si tiene el canal Correo ([Flota](../../03-reglas-de-negocio.md#flota), punto 11).
- `POST /chofer/solicitudes-cambio` (pendiente).

## Criterios de aceptación

- Una visita cerrada sin señal aparece en oficina en cuanto vuelve la conexión, sin duplicarse.
- "En camino" envía el aviso al invitado una sola vez.
- La ubicación deja de enviarse al cerrar el turno.
