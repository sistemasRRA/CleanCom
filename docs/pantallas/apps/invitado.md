# App del invitado

**Plataforma:** Expo (React Native), Android y iOS. **Rol:** Invitado.

Autoservicio como Uber o DiDi, pero para tintorería: el invitado pide su servicio solo, sigue a su chofer en el mapa y ve cada etapa de su pedido. Usa el mismo motor de agenda que la pantalla Agendar de oficina.

## Registro y acceso

- Celular + código por WhatsApp (SMS de respaldo con Twilio). Al registrarse crea un PIN de 4 números; la sesión queda abierta hasta "Cerrar sesión", y para volver a entrar basta el PIN (o huella o Face ID). "¿Olvidaste tu PIN?" manda un código para crear otro. Reglas en [Acceso a la app del invitado](../../03-reglas-de-negocio.md#acceso-a-la-app-del-invitado).
- Si el teléfono ya existe en el CRM, se liga a esa ficha y el invitado confirma sus datos y direcciones; si no, se crea con fuente "App" y se pregunta una vez "¿cómo nos conociste?".
- También puede entrar desde el link de "Invitar a la app" que manda oficina.
- Fuente o campaña capturada del link o código con el que llegó.
- Antes de usar la app acepta el aviso de privacidad y los términos y condiciones (y otra vez cuando oficina publica una versión que lo pide). Desde Mi cuenta puede eliminar su cuenta. Reglas en [Documentos legales](../../03-reglas-de-negocio.md#documentos-legales) y [Eliminar la cuenta](../../03-reglas-de-negocio.md#eliminar-la-cuenta).

## Pedir servicio

1. Dirección guardada o ubicación actual marcada en el mapa (autocompletado de Google).
2. Línea de servicio, prendas aproximadas y notas para el chofer.
3. Fecha propuesta por el motor (primera disponible de su zona), con opción de otro día disponible y turno (mañana, tarde o cualquier hora). No hay hora específica ni prioridad.
4. Beneficios vigentes para aplicar.
5. Confirmar: aviso por push; el pedido aparece en Pedidos de oficina.

## Seguimiento

- Chofer en camino: foto, nombre y placa de la unidad (como Uber), mapa con la ubicación del chofer y hora estimada; botón para llamar o escribir.
- Etapas del pedido con aviso en cada cambio.
- Encuesta NPS al entregar.

## Cambios y cancelación

- Cambiar día: antes de las 12:00 → desde el día siguiente; a partir de las 12:00 → desde dos días después.
- Cancelar: hasta las 13:00 del día anterior a la recolección; después, el botón indica que debe contactar a oficina.
- Siempre en hora de Ciudad de México, sin importar la zona horaria del teléfono.
- La fecha y el turno de la entrega no se eligen ni se cambian desde la app (decisión de CleanCom, 24 nov 2026): dependen de la operación y la demanda, y los programa oficina con "Programar entrega". El invitado ve la fecha en su seguimiento.

## Otras secciones

- **Mis beneficios:** sellos y cupones con vencimiento y código.
- **Nuestros servicios (hecho):** pestaña "Servicios" (entre Pedir y Mis pedidos) con la lista de precios de oficina por servicio: cada uno con su ícono y "Desde $59"; al abrirlo, sus prendas con − y +. El total estimado lo calcula `POST /precios/cotizar` (sin descuentos: se aplican al recibir el pedido) con la nota de la cotización, y "Pedir servicio" abre Pedir con esas prendas (`/pedir?prendas=12:2,15:3.5`). Ver [Precios y cotización](../../03-reglas-de-negocio.md#precios-y-cotización).
- **Prendas al pedir (hecho):** en "Pedir servicio", cada servicio elegido trae "Elige tus prendas de … (opcional)", plegado, con − y + y el total estimado. Cada prenda marca su servicio, las prendas aproximadas vacías toman las piezas elegidas y se mandan en `POST /agenda/agendar` (`prendas`). El seguimiento del pedido las muestra con el total estimado (`prendas` en `GET /yo/pedidos/{id}/seguimiento`). Reglas en [Prendas del pedido](../../03-reglas-de-negocio.md#prendas-del-pedido).
- **Mis pedidos:** historial con tickets.
- **Mis direcciones** y **Mis datos**.
- **Avisos (hecho, semana 7):** en Mis datos, interruptores de notificaciones en la app, WhatsApp de tu servicio y promociones por WhatsApp (`receivesPush`, `receivesWhatsApp`, `receivesPromotions` en `GET|PUT /yo`). Ver [preferencias de aviso](../../03-reglas-de-negocio.md#tipos-de-invitado).
- Empresas con convenio: cada contacto con su cuenta, ligado a la ficha de la empresa.

## Endpoints

- `POST /auth/codigo`, `POST /auth/verificar` (hecho): código de 6 dígitos; solo se guarda su hash. Vale `Acceso.CodigoMinutos` (10), con `Acceso.CodigoIntentos` (5), uno nuevo tras `Acceso.CodigoReenvioSegundos` (60) y hasta `Acceso.CodigosPorHora` (5); además 10 peticiones por minuto por IP. Un celular que ya está en el CRM se liga a ese invitado; si no, se crea con fuente "App" (o la campaña del link) y `newInvitado: true` para pedir nombre y "¿cómo nos conociste?". La primera vez se le crea un usuario con rol Invitado. Mientras no esté WhatsApp (semana 6), en desarrollo el código se escribe en el log del API (`AccessCodes:LogToConsole`); en otro ambiente el API responde que el acceso con celular aún no está disponible. Con `forgotPin: true` borra el PIN anterior; responde `needsPin` cuando falta crearlo.
- `POST /auth/pin` (hecho): entra con celular y PIN; `Acceso.PinIntentos` (5) antes de bloquearlo y el mismo límite por IP que el código. `GET/PUT /auth/pin`: si ya tiene PIN, crearlo o cambiarlo (con `currentPin`). `POST /auth/pin/comprobar`: confirma el PIN antes de guardarlo para huella o Face ID. La sesión del invitado dura `Acceso.SesionDias` (90) desde su último uso.
- `GET /legal/{slug}` (sin sesión), `GET /yo/legal`, `POST /yo/legal/aceptar` (hecho): la versión vigente de cada documento y lo que falta aceptar. `POST /yo/eliminar-cuenta` (hecho): anonimiza sus datos; 400 con un pedido en curso.
- `GET|PUT /yo`, `GET|POST|PUT|DELETE /yo/direcciones` (hecho): sin notas de oficina; el celular no se cambia; la zona sale de la dirección (una zona puesta a mano por oficina se conserva). `profileComplete` dice si ya dio su nombre y cómo nos conoció.
- `POST /agenda/disponibilidad`, `POST /agenda/agendar` (hecho; mismos que oficina, con reglas de rol Invitado): solo para sí y sus direcciones; sin hora específica, prioridad, zona a mano ni hora de registro (siempre ahora); el pedido queda con origen App.
- `GET /yo/pedidos`, `GET /yo/pedidos/{id}/seguimiento` (hecho): etapas con su hora y el estado de la visita de hoy; solo los propios (otro responde 404). Mientras la visita está en camino trae también `chofer`: nombre de pila, placa de la unidad (`plate`), versión de su foto (`photoVersion`, null sin foto), ruta y color, última posición con su hora y `signalLostAt`, la dirección en el mapa y `estimatedArrival` ([reglas · GPS del chofer](../../03-reglas-de-negocio.md#gps-del-chofer)); fuera de "en camino" es `null`. La foto se pide a `GET /yo/pedidos/{id}/chofer/foto?v={photoVersion}` con el token (404 sin foto o fuera de "en camino"). También `canChangeDay`, `canCancel` y `cancelUntil`, que deciden qué botones muestra la app.
- `GET /yo/pedidos/{id}/cambiar-dia`, `POST /yo/pedidos/{id}/cambiar-dia` `{ date }`, `POST /yo/pedidos/{id}/cancelar` `{ note }` (hecho, semana 6): los días con lugar desde la fecha mínima del cambio (sin el día actual); el cambio usa el mismo motor y candado de la agenda y, si el día se llenó mientras tanto, responde `scheduled: false` con el siguiente; cancelar después del corte responde 400 con "comunícate con oficina". Reglas en [Cambios y cancelaciones](../../03-reglas-de-negocio.md#cambios-y-cancelaciones-desde-la-app-del-invitado).
- `POST /yo/dispositivos` (hecho, semana 6): registra el token de push del dispositivo; con uno registrado, los avisos de sus pedidos van por push en lugar de WhatsApp. La app pide permiso de notificaciones al entrar con sesión y lo manda cada vez que abre; tocar un aviso abre su pedido. "Cerrar sesión" lo quita (`POST /yo/dispositivos/quitar`) para que el siguiente que entre en ese teléfono no reciba avisos de otro. Ver [Notificaciones push](../../04-integraciones.md#notificaciones-push).
- `GET /precios`, `POST /precios/cotizar` (hecho): la lista sin promociones y la cotización sin descuentos.
- `GET /yo/beneficios` (hecho, semana 6): sellos y cupones con su código, estado (disponible, apartado, usado, vencido) y vencimiento. `POST /agenda/agendar` recibe `beneficioIds` para apartarlos en el pedido.
- `POST /yo/encuestas/{id}`.
- Ubicación del chofer en vivo: la app vuelve a pedir el seguimiento cada 10 s mientras va en camino (y cada 30 s el día de la visita, para enterarse de que salió). No se usa un hub de SignalR: el chofer manda su ubicación cada 30 a 60 s, así que el retraso es el mismo y en el celular una consulta periódica es más robusta que una conexión abierta.

## Cómo quedó (semana 5)

- **Acceso:** bienvenida → celular → código de 6 dígitos (se verifica solo al escribir el sexto, con cuenta regresiva para pedir otro y "Cambiar el número"). Después, "Crea tu PIN" (escribirlo y confirmarlo) y, si el teléfono tiene huella o Face ID, la oferta de usarla. Con el celular recordado la app abre en "Hola de nuevo, Ana" con el PIN (se revisa solo al escribir el cuarto), "Entrar con huella" o "Entrar con Face ID", "¿Olvidaste tu PIN?" y "Entrar con otro número"; desde el celular también hay "Ya tengo PIN" para un teléfono nuevo. La cuenta sigue al celular: si oficina pasa ese número a otro invitado, la cuenta se liga al nuevo.
- **Documentos legales:** la bienvenida tiene "Aviso de privacidad" y "Términos y condiciones" antes de entrar. Con sesión, si falta aceptar alguno, la app muestra "Antes de empezar" (o "Actualizamos nuestros documentos" con una versión nueva) sobre todo lo demás: cada documento tiene su casilla "He leído y acepto…" y "Leer" para abrirlo ahí mismo; "Continuar" se activa con todas marcadas y registra la aceptación de cada uno. Se revisa al entrar y cada vez que la app vuelve al frente.
- **Perfil:** un invitado nuevo (o del CRM sin "¿cómo nos conociste?") da su nombre, correo opcional y elige una opción del catálogo de oficina antes de entrar. Después se edita en Mi cuenta.
- **Inicio:** "Pedir servicio" y los pedidos en curso.
- **Pedir servicio:** dirección guardada u "Otra dirección" (código postal → colonias y alcaldía del catálogo oficial; la zona la pone el API), líneas de servicio, prendas aproximadas y notas para el chofer, turno (mañana, tarde o cualquier hora), primer día disponible de su zona u otro con lugar, y Confirmar. Fuera de cobertura lo dice y no deja confirmar. Si el día se llenó mientras tanto, propone el siguiente.
- **Mis pedidos y seguimiento:** etapas con su hora, "Tu visita es hoy" / "va en camino" / "llegó" el día de la visita.
- **Mi cuenta:** mis datos, mis direcciones (agregar, editar con el lápiz, quitar), Seguridad ("Crea tu PIN" o "Cambiar mi PIN" y el interruptor "Entrar con huella" o "Entrar con Face ID" de ese teléfono), Privacidad (Aviso de privacidad y Términos y condiciones), modo oscuro, cerrar sesión y "Eliminar mi cuenta" (confirmación que dice qué se borra y qué se conserva; si tiene un pedido en curso lo dice y no elimina). En "Pedir servicio" cada dirección también tiene su lápiz.
- **Dirección en el mapa:** al agregar o editar, "¿Dónde está en el mapa?" con "Buscar mi dirección" (`GET /direcciones/ubicar`, OpenStreetMap; dice qué tan preciso fue), "Usar mi ubicación" (pide permiso de ubicación solo al tocarlo) y el mapa para tocar o arrastrar el pin. La ubicación se guarda con la dirección: decide la zona y es el destino del chofer en el seguimiento. Es opcional; sin ella la zona sale del código postal.
- **Chofer en el mapa (semana 6):** con la visita en camino, el seguimiento muestra la foto del chofer (o un ícono sin foto), "Luis va en camino", "Unidad con placas NY9050C", "Llega aproximadamente a las 11:24 a.m." y un mapa con el chofer (en el color de su ruta, gris sin señal) y la casa; se actualiza solo y al marcar Llegué cambia a "Tu chofer llegó". Apple Maps en iPhone y Google Maps en Android (`react-native-maps`); en Expo web, solo para desarrollo, el mapa de OpenStreetMap. Falta el botón para llamar o escribir (ver pendientes).
- **Cambiar día y cancelar (semana 6):** en el seguimiento de una recolección que falta por hacer, "¿Necesitas cambiar algo?" con "Cambiar día" (los días con lugar desde la fecha mínima, como chips) y "Cancelar pedido" (confirmación en la misma pantalla con "¿Por qué? (opcional)"), y hasta cuándo se puede cancelar. Pasado el corte, en lugar del botón dice que hay que comunicarse con oficina.
- **Beneficios (semana 6):** "Mis beneficios" con los disponibles y apartados (código para mostrar en oficina) y los usados y vencidos. En "Pedir servicio", el paso Beneficios lista los disponibles; elegir un cupón de una línea que no estaba la agrega al servicio. Quedan usados al recoger.
- Falta (semana 6): avisos push y por WhatsApp (el código hoy solo se ve en el log del API en desarrollo). Un invitado que ya estaba en el CRM entra directo sin el paso de "confirmar sus datos y direcciones".

## Publicación en tiendas

Lo que piden App Store y Google Play y dónde está:

- **Política de privacidad pública:** `<liga pública>/aviso-de-privacidad` (sin sesión). También dentro de la app (bienvenida y Mi cuenta).
- **Eliminar la cuenta dentro de la app:** Mi cuenta › Eliminar mi cuenta. Google pide además una liga web: `/eliminar-cuenta`.
- **Términos y condiciones:** no los piden; están en `/terminos-y-condiciones` y en la app.
- **Permisos con su motivo:** ubicación ("Usar mi ubicación") y Face ID, en `app.json`.
- **Cuenta para el revisor de Apple:** un celular de prueba con PIN; el revisor entra con "Ya tengo PIN" sin necesitar el código de WhatsApp.
- **Formularios de datos** ("Privacidad de la app" en App Store Connect y "Seguridad de los datos" en Play Console): nombre, teléfono, correo, dirección y ubicación aproximada y precisa (solo al tocarla), historial de compras (pedidos), identificador del dispositivo (notificaciones). Se usan para el servicio y, con permiso, para promociones; no se usan para rastrear ni se venden; se cifran en tránsito y el invitado puede pedir que se eliminen.

Campos que se llenan en cada consola. `<liga pública>` es la dirección donde quede la web para clientes (ver [Dominios](../../07-despliegue-vps.md#dominios-sugeridos)); se decide antes de subir la app, porque cambiarla obliga a actualizarla en las dos consolas.

**App Store Connect (Apple)**

| Campo | Qué va |
| --- | --- |
| Privacidad de la app › URL de la política de privacidad (obligatorio) | `<liga pública>/aviso-de-privacidad` |
| Privacidad de la app › Tipos de datos | Los del punto "Formularios de datos" de arriba |
| Información de la app › URL de soporte (obligatorio) | Página de contacto de CleanCom (sitio web o WhatsApp) |
| Información de la app › Contrato de licencia (EULA) (opcional) | `<liga pública>/terminos-y-condiciones`, o el estándar de Apple |
| Revisión de la app › Información de inicio de sesión | Celular de prueba y su PIN |
| Revisión de la app › Notas | "Entra con *Ya tengo PIN*. El aviso de privacidad está en la bienvenida y en Mi cuenta. Para eliminar la cuenta: Mi cuenta › Eliminar mi cuenta." |

**Google Play Console**

| Campo | Qué va |
| --- | --- |
| Contenido de la app › Política de privacidad (obligatorio) | `<liga pública>/aviso-de-privacidad` |
| Contenido de la app › Seguridad de los datos | Los del punto "Formularios de datos" de arriba |
| Seguridad de los datos › Eliminación de la cuenta: URL (obligatorio) | `<liga pública>/eliminar-cuenta` |
| Contenido de la app › Acceso a la app | Celular de prueba, su PIN y las mismas instrucciones que para Apple |

Antes de enviar: abrir las tres ligas en un navegador sin sesión y entrar a la app con el celular de prueba.

## Criterios de aceptación

- Un invitado no puede ver datos ni ubicación de pedidos que no son suyos.
- La ubicación del chofer solo se muestra mientras su parada está "en camino".
- Cambio el día 2 a las 12:01 → la fecha más próxima ofrecida es el día 4.
