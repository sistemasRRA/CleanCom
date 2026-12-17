# Pendientes y fase 2

## Por confirmar con CleanCom

- [ ] **Textos legales (pedidos al área legal):** aviso de privacidad y términos y condiciones finales. Hoy están publicados como versión 1 los borradores del sistema, con lo que falta entre corchetes: razón social, domicilio, correo y teléfono para derechos ARCO, área responsable, plazos de respuesta según la ley vigente, autoridad de protección de datos vigente, proveedor del servidor y del POS, formas de pago y facturación, tope de indemnización por prenda, días para reclamar, qué pasa con las prendas no recogidas y cargo por visita fallida. Al tenerlos, publicarlos en Operación › Documentos legales con "Pedir que lo acepten otra vez".
- [ ] **Plazos de conservación:** cuánto tiempo se guardan los pedidos y tickets de una cuenta eliminada y las fotos de evidencia (hoy no se borran). Al definirlos, un proceso que los anonimice o retire al vencer.
- [ ] **Página `/eliminar-cuenta`:** dice que sin la app se escriba a los contactos del aviso de privacidad. Cuando estén, poner ahí el correo directo.
- [ ] **Aviso de privacidad de los choferes:** su GPS, fotos y checklist se cubren normalmente con un aviso laboral aparte, no con el del invitado. Confirmar con el área legal.
- [ ] **Invitados capturados por teléfono en oficina:** mandarles la liga del aviso de privacidad (por ejemplo, en el primer WhatsApp de confirmación).
- [ ] **Dirección pública de los documentos legales:** qué liga se da a los clientes y se captura en App Store Connect y Play Console: el sitio de CleanCom (recomendada), un subdominio para clientes o `oficina.<dominio>` tal cual. Ver [Despliegue](07-despliegue-vps.md#dominios-sugeridos). Decidir antes de subir la app.
- [ ] **Celular de prueba para los revisores de las tiendas:** un número real con su invitado y su PIN (sin pedidos en curso), para Apple y Google. No usar el de una persona del equipo, porque los revisores pueden eliminar la cuenta al probar.
- [ ] Sistema POS y cómo llega hoy su información (API, base de datos o archivo). Mientras tanto los tickets se capturan a mano en Tickets en planta.
- [ ] Cerrar visita: formas de pago de referencia (hoy Efectivo, Tarjeta y Transferencia). Confirmar la lista y si hay "ya pagado" o "a crédito".
- [ ] Cerrar visita: los motivos de "no realizada" usan el catálogo de entregas fallidas también para recolecciones. Confirmar si se separan.
- [ ] Cerrar visita: `Visita.FotoObligatoria` pide foto también en traslados, convenios e insumos. Confirmar si solo aplica a invitados.
- [ ] Cerrar visita: la firma del invitado es opcional en la entrega (el KPI "Tickets firmados" mide cuántas la tienen). Confirmar.
- [ ] Cerrar visita: una recolección no realizada se reprograma sola y no cuenta como intento fallido. Confirmar.
- [ ] App del chofer sin señal: un "Llegué" guardado sin señal que al enviarse queda fuera de radio se rechaza (pide confirmar) y se muestra como no guardado; el chofer lo vuelve a marcar. Confirmar si se registra directo como "fuera de radio".
- [ ] Tickets en planta: escanear con la cámara de la tableta (hoy funciona con escáner de código de barras o teclado). Confirmar qué código trae impreso el ticket del POS.
- [ ] Tickets en planta: no hay "deshacer listo"; si se marca por error, se regresa el pedido a En planta en Pedidos. Confirmar si se necesita.
- [ ] Un pedido Listo que recibe otro ticket: hoy hay que regresarlo a En planta a mano primero. Confirmar si debe regresar solo.
- [ ] Base de datos que usa la app actual y respaldo para migrar.
- [ ] Cobertura de cada zona (F1 a K3): qué códigos postales y colonias atiende cada una, para capturarla en Operación › Cobertura. Ya no viene del Excel máster.
- [ ] Dirección de la base (`Base.Direccion`): dice "Los Alpes, 01710", pero en el catálogo oficial de Correos de México Los Alpes es el CP 01010 y el 01710 es Ampliación Alpes o Las Águilas. Confirmar cuál es la correcta.
- [x] Características y sistema operativo del VPS: AWS EC2, Windows Server 2022 Datacenter, 16 GB de RAM (ver `07-despliegue-vps.md`).
- [ ] Tipos de pagos por unidad (tenencia o refrendo, crédito o arrendamiento, póliza en pagos, otros).
- [ ] Días de proceso prometidos por línea de servicio (planchaduría, lavandería, tintorería, sastrería, calzado).
- [ ] Días permitidos por etapa del pedido antes de marcarlo atrasado.
- [ ] Destinatarios de cada aviso de flota.
- [ ] Textos iniciales del catálogo de motivos (no entrega, atraso en planta, resultado de contacto). El catálogo existe pero arranca vacío. "Cómo nos conoció" ya arranca con las 9 opciones del sistema actual.
- [ ] Tipo de invitado Convenio frente a Empresa: la regla decía "Empresa (convenio)" como uno solo; se separaron como en el sistema actual. Confirmar qué cambia entre ellos (precios, facturación con `Empresa`, métricas) y si un convenio se liga a su empresa.
- [x] "Recibe avisos por WhatsApp": se separó en tres preferencias (push, WhatsApp de servicio y WhatsApp de promociones). Apagar WhatsApp de servicio evita los avisos operativos por WhatsApp; las promociones van aparte.
- [ ] Preferencias de aviso: WhatsApp de promociones arranca apagado para todos, incluidos los invitados que ya existen (Meta pide aceptación para marketing). Confirmar si oficina tiene la aceptación de algunos para marcarla, y si la app debe preguntarla al registrarse.
- [ ] Permisos iniciales de Administración (todo menos Roles y permisos), Gerencia (ver todo menos Usuarios y Operación), Logística (rutas, paradas, pedidos, panel y unidades), Telemarketing (agendar, CRM y WhatsApp; ver promociones y pedidos) y Planta (tickets en planta y ver pedidos). Son una propuesta; se ajustan en Usuarios › Roles y permisos.
- [ ] Equipo de los choferes: tableta de la empresa, celular (propio o de la empresa) o ambos; Android, iPhone o ambos. La app es responsiva, pero cambia cómo se distribuye.
- [ ] Distribución de la app del chofer (no se publica en búsquedas de las tiendas). Propuesta: Android con APK interno o prueba interna de Google Play; iOS con Ad Hoc mientras sean menos de 100 equipos y después como app no listada en el App Store. Cambios de JavaScript con EAS Update.
- [ ] App del invitado, chofer en camino: el botón "llamar o escribir" ¿marca al celular del chofer (`Operador.Phone`, dato personal) o a oficina? Si es oficina, falta su número en Configuración. Pospuesto por CleanCom (24 nov 2026): por ahora el seguimiento no muestra teléfonos ni el botón.
- [ ] Programar entrega: la demo tiene "La ropa está lista desde" para mover el primer día que se ofrece. Hoy se ofrecen días desde hoy y la entrega se programa cuando el pedido está Listo (o En planta, parcial). Confirmar si hace falta.
- [ ] Capacidad de prendas por ruta: Operación la pide "por ruta", pero las reglas la marcan como general (`Unidad.CapacidadPrendas`) y la unidad ya tiene la suya. Por ahora no se sobrescribe por ruta.

## Decisiones de implementación por revisar

- [ ] Restablecer contraseña por link o código (usuarios.md): necesita WhatsApp o correo (semana 6). Mientras, oficina asigna una contraseña temporal.
- [ ] Mapa de la dirección con OpenStreetMap (Nominatim y mosaicos públicos) mientras no estén las llaves de Google. Su política de uso es para poco volumen: en producción poner en `Geocoding:UserAgent` un correo de contacto de CleanCom, y pasar a Google Geocoding (o un servidor propio) cuando lleguen las llaves o crezca el uso, por ejemplo con la app del invitado.
- [ ] Verificación en dos pasos para Administración: no está en la semana 1.
- [x] Bitácora de cambios: invitados y direcciones, pedidos, rutas y zonas, metas, usuarios y permisos (ver `03-reglas-de-negocio.md#bitácora-de-cambios`).
- [ ] Bitácora: el CRM la muestra en la ficha y Administración en Usuarios › Bitácora. Confirmar si Pedidos, Rutas y Usuarios deben mostrar la bitácora de cada registro en su propia pantalla, y cuánto tiempo se guarda (hoy sin límite; cuenta para los 10 GB de SQL Server Express).

- [x] Agenda: el aviso "cita agendada" al invitado (semana 6, modo de prueba: WhatsApp por mandar a mano, push simulado).
- [x] App del invitado: al pedir, cambiar día o cancelar, oficina lo ve en la campana del menú (semana 6).
- [ ] Avisos: crear la cuenta de Meta Business (número nuevo, verificación) y pedir la aprobación de las 9 plantillas de utilidad (`cleancom_*`, ver WhatsApp y metas › Plantillas) y la de autenticación del código; tardan días. Mientras, los WhatsApp se mandan a mano.
- [ ] Avisos push: hechos la app (`expo-notifications`, registro y "quitar" al cerrar sesión, abrir el pedido al tocar) y el remitente real (`ExpoPushSender`, con `Push__Expo__Enabled`), con un proyecto de EAS y de Firebase **de pruebas** (`backend7cleans-team`, `cleancom-3977a`). Falta: (1) subir `google-services.json` a EAS (`GOOGLE_SERVICES_JSON`) y probar con una compilación de desarrollo en un Android real; (2) llave APNs con la cuenta de Apple Developer para iPhone; (3) al tener las cuentas de CleanCom, transferir el proyecto de EAS y cambiar el de Firebase (nuevo `google-services.json` y nueva llave FCM V1); (4) leer los recibos de Expo (`getReceipts`, unos minutos después) para dar de baja también los dispositivos que fallan después de aceptar el envío.
- [ ] Avisos push: si un push falla en todos los dispositivos (app desinstalada), el aviso queda fallido y no se reintenta por WhatsApp; los siguientes avisos ya van por WhatsApp. Confirmar si ese aviso debe mandarse también por WhatsApp.
- [ ] Avisos: "chofer en camino" sin hora estimada ni liga de seguimiento: falta la página pública de seguimiento (o liga a la app) y decidir si la hora estimada va en el WhatsApp.
- [ ] Avisos: los textos de las plantillas son una propuesta; CleanCom los revisa en WhatsApp y metas (deben coincidir con lo que apruebe Meta).
- [ ] Avisos pendientes de canal: correo (restablecer contraseña, avisos de flota), SMS de respaldo del código (Twilio) y campañas de Promociones. La campana ya muestra las fallas de la app del chofer y los vencimientos, pagos y servicios de las unidades (proceso "Avisos de flota", 00:30).
- [ ] Agenda: la propuesta de "ruta más factible" para direcciones fuera de cobertura llega con la optimización de Google (semana 3); mientras, oficina elige la zona a mano.
- [ ] Folio del pedido: falta definir su formato; por ahora se usa el id.
- [ ] Viajes: la regla decía "en orden y seguidos"; con las vueltas reales (Operadora carga en Leones en la mañana y entrega en Cuautitlán en la tarde) quedó "en orden", cada paso con su turno y hora límite. Confirmar.
- [ ] Lavafan (ruta K, viernes): confirmar dirección completa (la colonia no venía) y hora real; la plantilla decía 4:00.
- [ ] Rutas, motor de rutas (docs/03, Rutas y optimización). Etapa 1 hecha: el motor se elige en la configuración (`Routing`), con respaldo y traslados guardados. Etapa 2 en código: `GraphHopper` (tiempos por calle, mapa de OpenStreetMap, costo por vuelta) con el optimizador propio, en el mismo servidor Windows (opción elegida: sin VPS Linux aparte, sin VROOM). Falta:
  - **Instalar GraphHopper en el servidor** con `deploy/graphhopper/install.ps1` y poner `Routing__TravelTimes=GraphHopper` en el API. Probado en un equipo de desarrollo con 16 GB: importación de 58 minutos con un máximo de unos 7 GB, trayectos de unos 8 ms y flujo completo con el API (detalle en `deploy/graphhopper/README.md`). En el servidor, revisar `logs\import.log` de la primera importación.
  - **Definir y calibrar `Ruta.FactorTrafico` antes de activar GraphHopper.** Con 1 los horarios salen muy optimistas: Leones → Roma da 11 minutos con calles libres, contra unos 35 en línea recta y lo que tarda de verdad con tráfico. Logística decidió empezar con 2.3 (25 ÷ 11, por estimar Leones → Roma en unos 25 minutos con tráfico): ponerlo en Operación antes de activar GraphHopper. Después se ajusta con el KPI "Factor de tráfico real" (manejo real / minutos de GraphHopper); si su detalle muestra horas muy distintas, un factor por franja horaria. Calibrar también los segundos por vuelta de `deploy/graphhopper/cleancom_turns.json` (de criterio: derecha 2, izquierda 6, izquierda cerrada 10).
  - **Factor de tráfico real, trayectos atípicos:** hoy cuentan todos. Un chofer que marca "Llegué" mucho después de llegar (o "En camino" antes de salir) infla el valor. Decidir si se descartan los trayectos muy fuera de rango y con qué límite (configurable).
  - **Hora estimada guardada:** se guarda al iniciar el turno; una parada agregada después la guarda al marcar "En camino" o "Llegué", con el plan de ese momento. Confirmar que así se mide "Llegadas a tiempo" (otra opción: guardarla al agregar la parada).
  - **Zonas conflictivas:** que Logística diga qué glorietas o cruces evitar; hoy se agregan a mano en el modelo de GraphHopper y piden reimportar.
  - Decidir cada cuánto se recalcula la hora de llegada que ve el invitado.
  - VROOM (optimizador libre que revisa el recorrido completo) queda para después; necesita Linux.
  - **Etapa 3, Google (solo si se solicita):** proyecto de Google Cloud con facturación, Routes API y Route Optimization con cuenta de servicio. Costo estimado con 8 rutas: Route Optimization gratis hasta 5,000 paradas optimizadas al mes y luego 10 USD por 1,000 (~8 USD al mes con Optimizar + inicio de turno; ~66 USD con los cuatro recálculos automáticos); Routes API con tráfico ~37 USD al mes para la hora del invitado cada 5 minutos, sin tráfico dentro de lo gratis.
  - Recálculos automáticos de la regla 5 (parada nueva o cancelada, cambio manual, inicio de turno, retraso mayor a 15 minutos), con un tope de veces por ruta al día.
  - Mientras se usa `LineaRecta` (y para el respaldo), ajustar `Ruta.VelocidadPromedio` y `Ruta.FactorDistancia` con lo real.
- [ ] Rutas: validar con Logística los pesos del optimizador propio, `Ruta.PesoRetraso` (10) y `Ruta.PesoHolgura` (0.2). Son de criterio, no salen de una regla ni de datos. Propuesta: tomar varios días de rutas reales, optimizarlos y comparar contra el orden que habría hecho Logística. Con 0.2, una parada de mañana va antes que una de cualquier hora aunque quede hasta unos 75 minutos más lejos; puede ser demasiado. Dejan de usarse si se cambia a VROOM o Google Route Optimization.
- [ ] App del chofer en Android: el mapa usa Google Maps y en la app instalada (no en Expo Go) necesita una llave de Maps SDK for Android en `android.config.googleMaps.apiKey` de `app.json`. Llega con las llaves de Google. En iPhone usa Apple Maps y no necesita llave.
- [ ] App del chofer: no hay "deshacer en camino" si lo marcó por error; mientras, oficina puede pedirle que marque Llegué al llegar. Confirmar si se necesita.
- [ ] App del chofer: una parada "en sitio" sin cerrar no bloquea la siguiente; oficina la ve en Rutas. Confirmar si debe bloquear.
- [ ] GPS del chofer: el recorrido guarda una ubicación cada 120 s o cada 100 m (`Gps.HistorialSegundos`, `Gps.HistorialMetros`), y se descartan las lecturas con precisión peor que `Gps.ToleranciaMetros`. Son valores propuestos: confirmar con Logística. La última posición vive en memoria del API; con un solo servidor basta, y si algún día hay varios se necesita un backplane de SignalR.
- [ ] Flota: el calendario de verificación por último dígito de la placa es el de la CDMX (engomados). Las trimotos (7J5BR, 7J6BR) quedaron "exentas de verificación". Confirmar si alguna otra unidad tiene holograma 0/00 o placa de otro estado, que verifican distinto.
- [ ] Flota: las 8 unidades se cargaron del sistema anterior (capturas de pantalla, 20 nov 2026) en la base de desarrollo; falta pasarlas a producción con la migración de datos. NY2221B y NY2222B tenían en el año su número económico (2221, 2222): se dejaron como modelo "Tornado 2221/2222", año 2023; confirmar el año real. Ninguna trae fecha de última verificación ni servicio registrado.
- [ ] Flota: servicio cada 10,000 km o 6 meses (`Unidad.ServicioCadaKm`, `Unidad.ServicioCadaMeses`), aviso de servicio 15 días antes y recordatorio cada 7 días después de la fecha (los lunes si se venció por km). Son valores propuestos: confirmar con Administración.
- [ ] Flota: los avisos se calculan y los que tocan hoy llegan a la campana de la web cada noche (00:30, Usuarios › Procesos); el envío por correo y el resumen semanal llegan con el correo. La falla reportada desde la app y el kilometraje de inicio y fin de turno ya llegan (semana 7); la falla se ve en Unidades y en la campana del menú, pero todavía no avisa por correo.
- [ ] App del invitado: acceso con código de 6 dígitos, 10 minutos, 5 intentos, reenvío al minuto y 5 por hora (`Acceso.*`). Son valores propuestos. El código llega por WhatsApp con las notificaciones (semana 6; plantilla de Meta categoría Autenticación) y SMS de Twilio de respaldo; mientras, solo funciona en desarrollo (código en el log).
- [ ] App del invitado: sin llaves de Google, la dirección se captura a mano (CP y colonia del catálogo) y el pin sale de "Buscar mi dirección" (OpenStreetMap por el API, 20 búsquedas por minuto por usuario), de "Usar mi ubicación" o de tocar el mapa; el autocompletado de Google llega con las llaves. En Android, la app instalada (no Expo Go) necesita la llave de Maps SDK for Android para mostrar el mapa, igual que la del chofer.
- [ ] App del invitado: un invitado que ya estaba en el CRM entra directo a la app; falta el paso de "confirmar sus datos y direcciones" de la primera vez. Confirmar si se quiere.
- [ ] Panel del día: llegada a tiempo y atraso con ±15 min (`Parada.ToleranciaLlegadaMinutos`) y "sin GPS" a los 10 min (`Gps.SinSenalMinutos`). Son valores propuestos: confirmar con Logística. "3 días o más en planta" usa `Planta.DiasProceso` general, no los días de cada línea de servicio.
- [ ] App del chofer: la ubicación en segundo plano pide permiso "Siempre". Apple y Google revisan ese permiso al publicar: hay que explicar en la ficha de la tienda que solo se usa durante el turno, y probarlo en las tabletas reales (algunos Android cierran apps en segundo plano para ahorrar batería y hay que excluir CleanCom Chofer de esa optimización).
- [x] Procesos nocturnos en Hangfire (dentro del API, guardado en SQL Server, esquema `hangfire`): estatus del CRM (00:05), paradas fijas (00:15), avisos de flota (00:30) y KPIs (1:00), hora de Ciudad de México. Si uno falla se reintenta 3 veces; se ven y se ejecutan a mano en Usuarios › Procesos, con el panel de Hangfire para el detalle. El envío de avisos sigue como servicio cada 10 s (no es nocturno). Ver `pantallas/oficina/usuarios.md#procesos`.
- [ ] Avisos de flota en la campana: los ve todo el que ve Unidades, Rutas o Panel del día, no solo los destinatarios de la regla ("Administracion" por omisión); los destinatarios se usarán para el correo. Confirmar con Administración si Logística debe verlos en la campana.
- [ ] Procesos: los horarios (00:05, 00:15, 1:00) están en código, no en Configuración de Operación, porque son técnicos (después del cierre del día y en orden). Confirmar si Administración quiere moverlos.
- [x] Estatus del CRM guardado (`crm_snapshots`): la lista, los conteos y "Llamar hoy" leen en SQL. Proceso nocturno a las 00:05 en Hangfire. Ver `03-reglas-de-negocio.md#frecuencia-y-estatus`. Con 5,000 invitados y 30,000 pedidos: lista de 0.19 s a 0.07 s, `/inicio` de 0.31 s a 0.06 s (base local).
- [ ] Configuración de Operación: se lee una vez por petición (caché del servicio, que vive lo que dura la petición), no una vez por valor. Una caché entre peticiones ahorraría una consulta más, pero tendría que limpiarse al guardar un cambio; por ahora no hace falta.
- [ ] Paradas fijas: tipo de parada (cliente final, convenio, insumos, traspaso) y qué se hace (recolección, entrega, entrega y recolección, traslado) son fijos, como en el sistema actual, y no usan el catálogo editable "Tipos de parada" de Operación. Confirmar si ese catálogo sigue siendo necesario o se quita.
- [ ] Buscar y ver invitados pide permiso de Agendar; cuando exista la pantalla Clientes (CRM) se abre también a ese permiso.
- [ ] Turno del chofer: no hay "reabrir turno" ni corrección del kilometraje desde la app si se capturó mal; oficina corrige el de la unidad en Unidades. Confirmar si oficina necesita corregir también el del turno.
- [x] Turno del chofer: foto del tablero (opcional) y pausa de comida con recálculo de horas (semana 7; ver `03-reglas-de-negocio.md#comida-del-chofer`).
- [ ] Comida del chofer: hoy solo cambia la hora estimada de las paradas pendientes; las ya cerradas no ajustan el plan con sus horas reales. Confirmar si oficina necesita que toda la ruta se recalcule con las horas reales del día (atrasos), no solo al regresar de comer.
- [ ] Checklist del turno: el correo de aviso necesita un servidor de correo (SMTP). Falta que CleanCom elija el proveedor (SendGrid, Amazon SES, Microsoft 365, Google Workspace…) y la cuenta remitente, por ejemplo avisos@cleancom.mx, con SPF y DKIM en su dominio. Mientras tanto, el aviso llega a la campana y en Evidencias y caja › Checklist dice "Correo no enviado: modo de prueba".
- [ ] Checklist del turno: un punto marcado "Con problemas" (por ejemplo llantas o reporte de desperfectos) hoy solo queda en el checklist y lo ve oficina. Confirmar si debe abrir sola una falla de la unidad (como "Reportar falla") o avisar al momento en la campana.
- [ ] Checklist del turno: el aviso de inicio se mide contra `Ruta.SalidaBase` (9:00, una sola hora para todas las rutas) y el de cierre contra `Ruta.RegresoMaximo` de cada ruta. Confirmar si alguna ruta sale a otra hora (por ejemplo una que empieza en la tarde) y necesita su propia hora de salida.
- [ ] Checklist del turno: en algunos Android la app de cámara ignora la petición de abrir la cámara frontal para la selfie; el chofer la cambia con el botón de la cámara. Probarlo en las tabletas reales.
- [ ] Checklist del turno: 12 fotos al iniciar y 12 al cerrar son unas 24 fotos por ruta al día (unos 5 MB por ruta con la compresión del teléfono), en el disco del servidor. Confirmar cuánto tiempo se guardan.
- [ ] Entregas en sucursal: ¿la sucursal debe confirmar lo que recibe (por ejemplo Planta en la web), además de las fotos del chofer? Hoy bastan las fotos.
- [ ] Aviso en camino con chofer y placa: las plantillas `cleancom_chofer_en_camino` y `cleancom_entrega_en_camino` ahora usan 3 variables (nombre, chofer, placa). Hay que darlas de alta o volver a aprobarlas en Meta con ese texto antes de conectar WhatsApp.
- [ ] Foto del chofer dentro del aviso: hoy la foto se ve en el seguimiento de la app (adonde lleva el push). Para mandarla en el propio WhatsApp hace falta una plantilla de Meta con encabezado de imagen, y para el push una imagen en la notificación de Expo; en los dos casos la foto debe estar en una liga pública firmada y con caducidad. ¿Se quiere?
- [ ] Corte de caja: mientras no se conecta el POS, oficina captura su monto a mano al cerrar. Con el POS conectado se llenará solo.
- [ ] Evidencias y caja: "Exportar a Excel" baja hasta 20,000 visitas por archivo (aprox. 4 meses de operación con 2 rutas). Para periodos más largos se exporta por partes.

- [ ] Promoción "Edredón o cobija al 20%": está ligada a Tintorería, pero en la lista de Precios los edredones y cobijas quedaron en "Blancos y hogar". Al cotizar no descuenta un edredón hasta que oficina cambie la línea de esa promoción en Promociones. ¿Se cambia?
- [ ] Cotizador: solo las promociones de porcentaje o monto son botones; los sellos de "artículo gratis" y "precio especial" (por ejemplo "Sneaker sencillo a $100") no se cotizan. ¿Se quieren también? Y ¿la cuponera debe salir como botón o solo los sellos y campañas?
- [ ] Permisos de Responder rápido y Precios: el API los da al arrancar solo mientras ningún rol tenga esa pantalla. Si oficina le quita la pantalla a todos los roles, al siguiente arranque vuelven los permisos iniciales.
- [ ] Precios del invitado: la app muestra la misma lista que oficina, con la leyenda "El precio final se confirma al recibir tu pedido". Confirmar si hay precios que no deben verse en la app (por ejemplo los de convenio).
- [ ] Prendas del pedido: hoy se eligen solo al agendar. ¿Oficina debe poder corregirlas después (por ejemplo al confirmar por WhatsApp)? ¿Y comparar el estimado con el ticket real del POS como indicador cuando esté conectado?
- [ ] Huella y Face ID de la app del invitado: probarlos en un build de desarrollo o de tienda. En Expo Go para iPhone Face ID no está disponible (la app pide el PIN); la huella en Android sí funciona.
## Reglas propuestas que conviene validar

- [ ] Promociones: los sellos se dan del segundo servicio en adelante al cerrar la recolección, según la línea "se da al cerrar un servicio de", y no se repiten mientras el invitado tenga uno sin usar. Confirmar la mecánica real de "Promociones Cruzadas" (por ejemplo, si un sello se gana con varias visitas). Los cinco sellos de la demo se capturaron sin línea que los dé ("cualquier servicio"), así que hoy un invitado recurrente recibe los cinco: confirmar qué servicio da cada uno (por ejemplo, ofrecer el de una línea que el pedido no trae). "Pago de contado" quedó en la mecánica en texto, no como forma de pago, porque contado puede ser efectivo o tarjeta: confirmar.
- [ ] Promociones: el primer servicio es el primer pedido del invitado que pasa de Agendado (recolectado); la cuponera da un cupón de cada promoción activa. Confirmar si un invitado que ya era cliente antes del sistema (migración) debe recibir cuponera.
- [ ] Promociones: un beneficio apartado queda usado al cerrar la recolección aunque el pedido luego cambie de fecha y pase su vencimiento. El mínimo del ticket y la forma de pago son informativos: los valida el POS. Confirmar.
- [ ] Promociones: metas de canje 40% y 30% y tope de 30% por sello (`Promociones.*`). Ya están capturados los cinco sellos de la demo; falta que CleanCom dé el beneficio impreso de cada cupón de la cuponera para activarlos.

- [ ] Orden de prioridad entre estatus del CRM cuando aplican varios: Inactivo, En riesgo, Le toca, Nuevo y Activo (Prospecto si no hay servicios). Así un invitado nuevo con fecha "le toca" aparece como Le toca.
- [x] KPIs: metas de la hoja "KPI's 2026 CleanCom" (1Q 2026) cargadas desde el 1 de enero de 2026, con metas por ruta para facturación, clientes nuevos y clientes atendidos.
- [ ] KPIs: asignar responsables a las metas (la hoja dice Dirección, Daniela y Gustavo; hay que darlos de alta como usuarios de oficina). Pedidos fuera de tiempo, toques por WhatsApp y servicios fuera de cobertura no tienen meta en la hoja.
- [ ] KPIs: la hoja trae "Recolecciones por ruta al día" verde 10 sin rojo ni súper verde, y tickets firmados y visitas con foto con verde 100 %: con eso, cualquier entrega sin firma o visita sin foto pinta rojo. Confirmar.
- [ ] KPIs: qué significa el valor "rojo" de la meta. Hoy es rojo todo lo que no alcanza verde y el número rojo solo se muestra. Confirmar si entre rojo y verde debe haber un color intermedio (amarillo) o si "rojo" es el umbral de la alerta al responsable.
- [ ] KPIs: "fuera de tiempo" se mide contra la primera fecha de entrega programada; confirmar si debe ser contra los días de proceso de la línea de servicio. "Cobro anticipado" cuenta el cobro de referencia del chofer en la recolección; confirmar si también cuenta lo pagado en tienda o en línea.
- [ ] KPIs: alerta al responsable cuando su indicador cae en rojo; llega con el correo (avisos pendientes de canal).
- [ ] KPIs: NPS y encuestas respondidas quedan sin datos hasta la encuesta de la app del invitado (cuándo se manda, por qué canal y la pregunta).
- [ ] "Llamar hoy" no excluye a quien ya tiene una recolección agendada; la lista lo muestra ("ya tiene recolección el …"). Confirmar si debe salir de la lista.
- [ ] Clientes y fuentes: "nuevos de marketing digital" ya se calcula con las opciones de "Cómo nos conoció" marcadas como marketing digital en Operación › Motivos, y de inicio solo viene marcada "Marketing digital (Meta / Instagram / Facebook)". Confirmar si otras cuentan (por ejemplo Google) y marcarlas.
- [ ] CRM: al fusionar duplicados, el invitado de la ficha conserva su WhatsApp y nombre. Confirmar si oficina debe poder elegir cuál se queda, y si fusionar debe quedar en una bitácora (llega con la bitácora por sección).
- [ ] CRM: "Invitar a la app" se manda desde el WhatsApp de oficina (link wa.me). Cuando el WhatsApp Business API esté conectado, confirmar si se manda solo como plantilla.
- [ ] Clientes y fuentes: el tipo "Convenios" junta convenio y empresa (ver la duda de Convenio frente a Empresa). Confirmar.
- [ ] Clientes y fuentes: "recurrente" es 120 días o menos desde su pedido anterior y "recuperado" más de 120; el documento decía "menos de 120", que dejaba fuera el día 120 exacto. Confirmar.
- [ ] Clientes y fuentes: mandar perdidos a una campaña llega con las campañas de WhatsApp (plantillas de marketing de Meta). La fuente capturada sola desde un link o código de campaña de la app también está pendiente.
- [ ] Clientes y fuentes: la venta es la de los tickets capturados en el periodo (fecha de captura), no la del pedido. Con el POS conectado se usará la fecha de venta del POS.

Se escribieron en `03-reglas-de-negocio.md` como propuesta razonable; confirmar antes de darlas por cerradas:

- [ ] Recolectado → En planta ocurre al llegar el primer ticket del POS ligado al pedido.
- [ ] Recálculo de ruta cuando el chofer va más de 15 minutos retrasado.
- [ ] Definición de estatus "Le toca" frente a la próxima visita de zona.
- [ ] Ventana de una hora específica (por ejemplo ±30 minutos).
- [ ] Vigencia del código de verificación (10 minutos, 5 intentos).
- [ ] PIN de la app del invitado: 4 números sin repetidos ni series, 5 intentos antes de bloquearlo y sesión abierta 90 días sin usarse (`Acceso.PinIntentos`, `Acceso.SesionDias`). La app no pide el PIN al abrir con la sesión abierta (como DiDi); si se quiere como en las apps de banco, sería una opción en Mi cuenta.

## Fase 2

- Pago en línea y cobro anticipado desde la app del invitado.
- Integración completa con el POS para canjes y conciliación automática.
- BigQuery con HubSpot, pauta y nómina; costo de adquisición por fuente.
- Inventario de insumos.
- Si hace falta reducir alcance para mantener las 12 semanas: Promociones, Clientes y fuentes y la bandeja de WhatsApp.
