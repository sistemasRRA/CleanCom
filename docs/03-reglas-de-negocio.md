# Reglas de negocio

Fuente única de las reglas del sistema. Todas se implementan en el API y tienen pruebas unitarias con los ejemplos de este documento. Toda hora se evalúa en hora de Ciudad de México (`America/Mexico_City`).

## Configuración

Valores iniciales, editables en la pantalla Operación. Cada cambio queda en historial y puede programarse a partir de una fecha. Los marcados con (R) pueden sobrescribirse por ruta.

| Clave | Valor inicial | Uso |
| --- | --- | --- |
| `Agenda.CorteMismoDia` | 13:00 | Después ya no entra el mismo día |
| `Agenda.CorteCambioDia` | 12:00 | Cambio de día desde la app del invitado |
| `Agenda.CorteCancelacion` | 13:00 del día anterior | Cancelación desde la app del invitado |
| `Ruta.SalidaBase` | 09:00 | Salida de la base |
| `Ruta.RegresoMaximo` (R) | 18:00 | Fin de ruta y alerta de horas extra |
| `Ruta.RegresoMaximoSabado` (R) | 14:00 | |
| `Turno.Manana` | 09:00 a 13:00 | |
| `Turno.Tarde` | 13:00 a 18:00 | |
| `Comida.Minutos` / `Comida.Desde` | 60 / 13:00 | Pausa dentro de la ruta |
| `Ruta.MetaRecolecciones` (R) | 10 | KPI y panel |
| `Ruta.CupoParadas` (R) | 14 | 10 recolecciones + 4 entregas; las fijas cuentan |
| `Unidad.CapacidadPrendas` | 140 | Aviso en planeación |
| `Planta.DiasProceso` | 3 | Por línea de servicio en `LineaServicio.DiasProceso` |
| `Parada.MinutosRecoleccion` | 15 | Horas estimadas |
| `Parada.MinutosEntrega` | 10 | |
| `Parada.MinutosTraslado` | 12 | Traslado o insumos |
| `Gps.ToleranciaMetros` | 300 | Validar llegada y evidencia; también descarta lecturas de GPS menos precisas |
| `Gps.HistorialSegundos` | 120 | Cada cuánto se guarda la ubicación del chofer en el recorrido |
| `Gps.HistorialMetros` | 100 | Distancia que guarda la ubicación antes de tiempo |
| `Unidad.ServicioCadaKm` | 10000 | Kilómetros entre servicios, si la unidad no tiene los suyos |
| `Unidad.ServicioCadaMeses` | 6 | Meses entre servicios, si la unidad no tiene los suyos |
| `Parada.ToleranciaLlegadaMinutos` | 15 | Llegada a tiempo (± minutos de la hora estimada) y aviso de atraso en el Panel del día |
| `Gps.SinSenalMinutos` | 10 | Minutos sin ubicación de un chofer en ruta para avisar "sin GPS" |
| `Visita.FotoObligatoria` | Sí | |
| `Visita.OrdenObligatorio` | Sí | El chofer registra las paradas en el orden asignado |
| `Fijas.DiasAnticipacion` | 7 | Generación automática |
| `Crm.DiasNuevo` | 45 | |
| `Crm.DiasInactivo` | 120 | También define recuperado y perdido |
| `Crm.FactorEnRiesgo` | 2 | Veces su frecuencia |
| `Crm.DiasNoContesto` | 1 | Volver a llamar si no contestó (registro de contacto sin fecha) |
| `Crm.DiasLlamarDespues` | 3 | Volver a llamar si pidió que le llamaran después |
| `Crm.DiasNoPorAhora` | 21 | Volver a llamar si dijo que no por ahora |
| `AppInvitado.MensajeInvitacion` | "Hola {nombre}, ya puedes pedir tu recolección…" | Texto de "Invitar a la app" del CRM; `{nombre}` es el primer nombre |
| `Pedido.DiasPermitidosPorEtapa` | Por etapa | Semáforo de atraso |
| `Ruta.VelocidadPromedio` | 18 | km/h para estimar traslados mientras no se conecta Google |
| `Ruta.FactorDistancia` | 1.4 | Distancia en calle respecto a la línea recta, mientras no se conecta Google |
| `Ruta.PesoRetraso` | 10 | Al optimizar, minutos de manejo que vale cada minuto que se llegaría tarde a una parada, mientras no se conecta Google |
| `Ruta.PesoHolgura` | 0.2 | Al optimizar, peso de cada minuto que le sobra a una parada antes de que cierre su ventana. Solo con el optimizador propio |
| `Ruta.FactorTrafico` | 1 | Multiplica los minutos de los motores que calculan con calles libres (GraphHopper). Se calibra con las llegadas reales |
| `Parada.VentanaHoraEspecifica` | 30 | Minutos antes y después de una hora específica |
| `Promociones.MetaCanjeSellos` | 40 | Meta de canje de los sellos, en % |
| `Promociones.MetaCanjeCuponera` | 30 | Meta de canje de la cuponera, en % |
| `Promociones.TopeSello` | 30 | % máximo de los sellos otorgados que puede tener un solo sello antes de avisar |
| `Unidad.KmMaximoPorTurno` | 400 | Km en un turno a partir de los cuales la app del chofer pide confirmar el kilometraje (evita errores de captura) |
| `Checklist.ToleranciaMinutos` | 20 | Minutos después de `Ruta.SalidaBase` (inicio) o de `Ruta.RegresoMaximo` (cierre) para hacer el checklist del turno y subir sus fotos; pasado ese tiempo, lo que falte se avisa por correo |
| `Checklist.CorreosAviso` | hola@cleancom.mx, marketing@7clean.mx, administracion@7clean.mx, luismiguel@ruizripol.mx | Quiénes reciben el correo de checklist faltante, separados por coma |
| `Sucursal.FotoObligatoria` | Sí | Foto obligatoria cuando el chofer entrega un pedido en sucursal o lo recibe de una |
| `Cotizacion.Nota` | (vacía) | Nota al final de cada cotización (Precios). Es la única clave que puede quedar vacía |
| `Acceso.PinIntentos` | 5 | PIN equivocados seguidos de la app del invitado; al agotarlos el PIN se bloquea hasta entrar con un código y crear uno nuevo |
| `Acceso.SesionDias` | 90 | Días que la app del invitado mantiene la sesión abierta sin usarse; cada uso los vuelve a contar. Oficina y chofer usan `Jwt:RefreshDays` (14) |
| `Acceso.RestablecerMinutos` | 60 | Minutos que vale la liga para restablecer la contraseña de oficina que llega por correo |
| `Acceso.RestablecerPorHora` | 3 | Ligas para restablecer la contraseña que se mandan por hora a un mismo usuario; las demás no salen |
| `Correo.PieLema` | Recolección y entrega de tu ropa, impecable y a tiempo. | Lema del banner al final de los correos (puede quedar vacío) |
| `Correo.PieDescripcion` | Tintorería a domicilio · Ciudad de México (CDMX) | Línea bajo el logo del banner (puede quedar vacía) |
| `Correo.PieWhatsApp` | 56 1001 9101 | WhatsApp del pie de los correos, con liga a wa.me (puede quedar vacío) |
| `Correo.PieCorreo` | hola@cleancom.mx | Correo de contacto del pie (puede quedar vacío) |
| `Flota.ResumenDia` | 1 | Día del resumen semanal de flota por correo: 1 lunes … 7 domingo; 0 lo apaga |
| `Flota.ResumenHora` | 07:00 | Hora a partir de la cual sale el resumen semanal de flota ese día |
| `Flota.ResumenDias` | 30 | Días hacia adelante que cubre el resumen semanal (además de lo vencido) |
| `Ruta.OptimizacionAutomatica` | Sí | Reacomodo cuando cambian las paradas: antes del turno la ruta se reacomoda sola; con el turno iniciado solo se sugiere un nuevo orden que Logística aplica |
| `Ruta.OptimizacionDiaria` | Sí | Optimización diaria de las rutas del día a la hora de `Ruta.OptimizacionHora`, con aviso en la campana |
| `Ruta.OptimizacionHora` | 07:00 | Hora de la optimización diaria |
| `Ruta.SugerenciaPorRetraso` | Sí | Con el turno iniciado, sugerir a Logística un nuevo orden cuando el chofer va tarde |
| `Ruta.RetrasoSugerenciaMinutos` | 15 | Minutos de retraso del chofer contra su hora estimada para sugerir a Logística un nuevo orden |

Notas de implementación:

- Cada cambio es un registro nuevo con `VigenteDesde`; aplica el más reciente que ya empezó. Un cambio programado a futuro no aplica hasta su fecha, y no se aceptan fechas pasadas.
- Si la ruta tiene valor propio en una clave (R), gana el de la ruta.
- Formatos: hora `HH:mm`, rango `HH:mm-HH:mm`, coordenada `latitud,longitud`, sí/no como `true`/`false`.
- Las claves agregadas después de la carga inicial (desde `Ruta.PesoRetraso`) no tienen registro hasta que se cambian en Operación: mientras tanto vale su valor inicial de esta tabla.
- `Pedido.DiasPermitidosPorEtapa` todavía no tiene clave: falta confirmar los días por etapa (ver pendientes).

## Zonas

1. Cada zona pertenece a una ruta. Las zonas EXT (por ejemplo K1EXT) siguen los días de visita de su zona núcleo.
2. **Días de visita (máster):** zona 1 lunes y jueves, zona 2 martes y viernes, zona 3 miércoles y sábado. El sistema actual tiene marcadas todas las zonas de lunes a sábado; se corrige al migrar.
3. **Zona por coordenadas:** la zona de una dirección se decide porque sus coordenadas caen dentro del polígono de la zona. Los polígonos se dibujan a partir de la cobertura actual de 156 códigos postales. Mientras una zona no tenga polígono dibujado, se usa su código postal (tabla de cobertura); si el CP está repartido entre zonas, decide la colonia. Una dirección que no cae en ninguna zona queda fuera de cobertura y oficina elige la zona a mano.
4. **Fuera de cobertura o en el borde:** si la dirección no cae en ningún polígono o cae en el borde de dos, el sistema propone la ruta más factible: la que suma menos tiempo y kilómetros a las paradas que ya tiene ese día. Oficina puede corregir la zona a mano (`ZonaAsignadaManual`). Estos servicios cuentan en el KPI "servicios fuera de cobertura".

## Agenda (motor único)

Usado por la web (Agendar) y la app del invitado. Dos operaciones:

### `disponibilidad(direccion, turno, horaRegistro)`

1. Obtener la zona por coordenadas y de ahí la ruta y sus días de visita.
2. Fecha mínima: si `horaRegistro` es antes de `CorteMismoDia`, hoy; si no, mañana.
3. Recorrer los días desde la fecha mínima y devolver el primero que: sea día de visita de la zona, no sea día inhábil y tenga cupo (`paradas que ocupan cupo < CupoParadas`), contando las paradas fijas de ese día.
4. Devolver también los siguientes días de la zona con su ocupación (por ejemplo "mar 3 nov 8/14") y la explicación en texto de cómo se calculó.

Ejemplo (sistema actual): zona K3, registro a las 18:51 después del corte de las 13:00 → no entra el mismo día → primer día con cupo: martes 3 de noviembre, lugar 9 de 14.

### `agendar(...)`

1. Repetir el cálculo dentro de una transacción con bloqueo por (ruta, fecha).
2. Si el cupo ya no alcanza, responder con la siguiente fecha disponible, sin crear nada.
3. Crear el pedido en etapa Agendado y la parada de recolección en la `RutaDia`.
4. Disparar el aviso "cita agendada".

- La **hora de registro** es automática en la app del invitado; en oficina es editable (para capturar una llamada de antes del corte). Desde la app tampoco se puede elegir la zona a mano ni agendar para otro invitado o con una dirección ajena.
- **Hora específica** y **prioridad** solo las puede usar oficina.

### Cambios y cancelaciones desde la app del invitado

| Situación | Regla | Ejemplo |
| --- | --- | --- |
| Cambio de día antes de `CorteCambioDia` | Nueva fecha mínima: día siguiente | Cambio el día 2 a las 11:59 → día 3 |
| Cambio de día a partir de `CorteCambioDia` | Nueva fecha mínima: dos días después | Cambio el día 2 a las 12:01 → día 4 |
| Cancelación | Permitida hasta `CorteCancelacion` (13:00 del día anterior a la recolección); después solo oficina | Recolección el día 5: cancela hasta el día 4 a las 13:00 |

La nueva fecha respeta además días de zona, días inhábiles y cupo.

Solo se cambia o cancela desde la app una **recolección que falta por hacer**: el pedido está en Agendado y el chofer no ha salido hacia ella (su parada sigue pendiente). Con el chofer en camino o en sitio, o con las prendas ya recogidas, la app pide comunicarse con oficina. Al cambiar de día, la parada anterior se da de baja y el historial del pedido guarda "Recolección reprogramada … Antes: …"; al cancelar, el pedido pasa a Cancelado con el motivo "Cancelado por el invitado desde la app" (más lo que escriba) y su parada sale de la ruta, igual que cuando cancela oficina.

## Rutas y optimización

1. Cada ruta sale de la base a `SalidaBase` y regresa a la base; la comida es una parada de `Comida.Minutos`.
   - **La base es el lugar de tipo Base de Operación › Tiendas y bodegas** (hoy Leones, Calz. de los Leones 165, en 19.3608092,-99.1968494). De sus coordenadas salen y a ellas regresan las rutas en la planeación, el optimizador, el regreso estimado, el mapa y los km de los KPIs. Siempre hay exactamente una, con coordenadas: no se puede desactivar ni cambiar de tipo, no se acepta una segunda base activa y no se guarda sin coordenadas. Para mover la base se editan su dirección y coordenadas. Ejemplo: se agrega "Base Coyoacán" de tipo Base → "Ya hay una base activa: Leones. …". Las claves `Base.Direccion` y `Base.Ubicacion` ya no se usan y no aparecen en Operación.
2. Ventanas por turno: mañana 09:00 a 13:00, tarde 13:00 a 18:00, cualquier hora = toda la jornada, hora específica = ventana corta alrededor de esa hora. Las restricciones escritas ("antes de las 4:00 p.m.", "después de cargar en Leones") se capturan como ventana o como paso de viaje.
3. **Viajes:** los pasos de un viaje (por ejemplo Florida → Del Valle → Florida) se visitan en orden. No tienen que ir seguidos: Operadora carga en Leones antes de las 12:00 y entrega en Cuautitlán por la tarde antes de las 14:00. Cada paso tiene su propio qué se hace, turno y hora límite ("Antes: a las 9:30 a.m."), que cierra su ventana.
4. **Posición fija:** una parada movida a mano o marcada como primera o última queda fija; el recálculo acomoda las demás.
5. El orden se calcula una ruta a la vez y solo ante cambios relevantes, nunca por cada lectura de GPS. Lo hace el proceso "Optimizar rutas" (cada 2 minutos), con tres interruptores independientes en Operación › Reglas: `Ruta.OptimizacionAutomatica` (cambios de paradas), `Ruta.OptimizacionDiaria` (optimización de la hora) y `Ruta.SugerenciaPorRetraso` (sugerencia por retraso).
   - **Antes de que el chofer inicie el turno** (el día de hoy o días siguientes), la ruta se reacomoda sola cuando se agrega, cancela o quita una parada (agenda, app del invitado, paradas fijas, Rutas) o cuando oficina mueve una a mano. Lo hecho en Rutas se reacomoda al momento; lo demás, en la siguiente corrida del proceso. Las paradas movidas a mano o fijadas como primera o última no se mueven (regla 4).
   - **A la hora de `Ruta.OptimizacionHora` (7:00)** se optimizan las rutas del día que tienen paradas, una vez al día, y la campana dice cómo quedó cada una: "Ruta optimizada" (sin alertas), o "Ruta por revisar" si quedó con alertas (horas extra, fuera de ventana, sin chofer…), si el chofer ya había iniciado el turno o si no se pudo calcular. Si el proceso no corrió a esa hora, lo hace en cuanto corre ese mismo día.
   - **Al iniciar el turno no se recalcula:** el chofer sale con el orden que ya tenía la ruta.
   - **Con el turno iniciado el orden no cambia solo.** Si se agrega o quita una parada, o el chofer va más de `Ruta.RetrasoSugerenciaMinutos` (15) minutos tarde contra la hora estimada de su siguiente parada, se calcula el mejor orden de lo que falta desde donde va el chofer (la última parada iniciada, o la base) y a partir de la hora actual (o del regreso de la comida). El retraso nunca cambia el orden por sí solo. Si mejora el plan (regreso más temprano o menos minutos tarde, con el peso de `Ruta.PesoRetraso`), queda como **orden sugerido** en Rutas y en la campana; solo quien edita Rutas (Logística) lo aplica o lo descarta. Cada retraso se revisa una vez por parada. Ejemplo: a las 11:00 se agenda una recolección en la Condesa para la Ruta F, que ya salió; la parada queda al final y Logística ve "Parada nueva: …. Regreso estimado a las 17:20 en lugar de las 17:45." con Aplicar y Conservar el orden actual.
   - Optimizar a mano con el turno iniciado ordena lo que falta desde donde va el chofer y deja sin efecto el orden sugerido.
   - **Motor de rutas intercambiable.** Dos piezas, cada una elegida en la configuración del API (sección `Routing`), sin cambiar código, pantallas ni apps:
     - **Tiempos de traslado** (`Routing:TravelTimes`):
       - `LineaRecta`: línea recta × `Ruta.FactorDistancia` a `Ruta.VelocidadPromedio`.
       - `GraphHopper`: km y minutos por calle con el mapa de OpenStreetMap, en el mismo servidor (`deploy/graphhopper`). Respeta sentidos y vueltas prohibidas, y cada vuelta cuesta segundos (más la izquierda, que cruza el tráfico). Calcula con calles libres, así que sus minutos se multiplican por `Ruta.FactorTrafico`.
       - Google Routes, si se solicita.
     - **Optimizador** (`Routing:Optimizer`): `Propio` (el costo de abajo, con los tiempos del motor configurado). Después, VROOM o Google Route Optimization.
     - La primera versión sale con la arquitectura libre (GraphHopper + optimizador propio); Google queda como opción si se solicita (ver costos en pendientes).
   - **Respaldo:** si el motor configurado falla o no responde en `Routing:TimeoutSeconds`, se usan la línea recta y el optimizador propio, y la ruta lo avisa ("Horarios estimados en línea recta: el motor de rutas no respondió." o "El motor de rutas no respondió: el orden se calculó con el algoritmo propio."). La operación nunca se detiene. Un nombre desconocido en la configuración impide que el API arranque.
   - **Una dirección que el motor no ubica** (fuera de su mapa): solo ese traslado va en línea recta, y la ruta avisa "Algunos traslados se estimaron en línea recta…".
   - **Traslados guardados:** el traslado entre dos puntos que da un motor con costo (dinero o tiempo de cálculo) se guarda (tabla `travel_legs`, por motor y franja horaria) y se vuelve a pedir pasados `Routing:CacheDays` días. Abrir una ruta muchas veces no pide nada nuevo; mover o agregar una parada solo pide los traslados nuevos. La línea recta no se guarda, porque es gratis. Se guarda lo que dio el motor, sin el factor de tráfico, así que un cambio de `Ruta.FactorTrafico` aplica de inmediato. La hora de llegada que ve el invitado se pide en el momento y no se guarda.
   - **Optimizador propio:** lo iniciado queda al frente, lo movido a mano en su lugar, luego Primera, Automática y Última. Dentro de cada grupo va primero la parada de **menor costo** desde donde está el chofer, y se repite desde ahí:

     costo = minutos hasta poder atenderla (traslado + espera a que abra su ventana) + `Ruta.PesoRetraso` × minutos que llegaría tarde + `Ruta.PesoHolgura` × minutos que le sobran antes de que cierre su ventana

     Ejemplo, a las 9:00 en Leones: una parada de mañana a 6 km (llega 9:28, le sobran 212 min) cuesta 28 + 0.2 × 212 = 70; una de cualquier hora a 2 km (llega 9:10, le sobran 530 min) cuesta 10 + 0.2 × 530 = 116. Va primero la de mañana; con `Ruta.PesoHolgura` en 0 iría primero la más cercana. Los valores iniciales (10 y 0.2) son de criterio y falta validarlos con rutas reales (ver pendientes).
6. **Alertas antes de guardar:** regreso estimado posterior a `RegresoMaximo` (horas extra), parada fuera de su ventana, prendas estimadas mayores a la capacidad de la unidad, unidad con seguro o verificación vencidos o falla abierta.
7. **Solo oficina reordena.** El chofer puede solicitar un cambio desde la app; oficina lo aprueba.

## Paradas fijas

1. Se generan solas cada noche para los próximos `Fijas.DiasAnticipacion` días, según días, ruta, turno y vigencia. No se generan en días inhábiles ni en fechas de excepción.
2. **Cuentan dentro del cupo de 14.** Ejemplo: la Ruta K con el Traspaso K (3 paradas) deja 11 lugares para invitados.
3. Una vuelta fija genera un `Viaje` con sus pasos en orden.
4. Regenerar un día reemplaza solo las paradas fijas de ese día que no se hayan iniciado.
5. Insumos: nota de texto, sin inventario.
6. La agenda cuenta las fijas también en los días que aún no se generan (más allá de `Fijas.DiasAnticipacion`). Una vez generado un día, cuentan sus paradas como cualquier otra; si oficina quita una de la ruta, no regresa sola.
7. Pausar, desactivar, cambiar o saltar una fecha de una fija reemplaza sus paradas desde hoy que no se hayan iniciado.

## Pedidos

### Etapas

`Agendado → Recolectado → EnPlanta → Listo → EntregaConfirmada → EnCamino → Entregado`, además de `Cancelado`.

| Transición | Disparador automático |
| --- | --- |
| Agendado → Recolectado | El chofer cierra la recolección en la app |
| Recolectado → EnPlanta | Llega el primer ticket del POS ligado al pedido |
| EnPlanta → Listo | Todos los tickets del pedido marcados como listos |
| Listo → EntregaConfirmada | Oficina programa la entrega con el invitado: día con cupo y turno (mañana, tarde o cualquier hora; la entrega no lleva hora específica). Sin elegir turno se conserva el de la última entrega o, si no hay, el de la recolección. El invitado no elige la fecha de entrega: depende de la operación y la demanda |
| EntregaConfirmada → EnCamino | El chofer marca "en camino" a esa entrega |
| EnCamino → Entregado | El chofer cierra la entrega con evidencia |

- Mover una tarjeta a mano está permitido; regresarla o entregarla a mano pide motivo y queda en el historial.
- **Cerrar la visita (app del chofer):** cerrar una recolección pide las prendas y pasa el pedido a Recolectado; cerrar una entrega pasa el pedido a Entregado (firma y pago de referencia opcionales). `Visita.FotoObligatoria` aplica a toda visita, realizada o no. Una visita se puede cerrar sin haber marcado en camino o llegué, con la misma regla de orden.
- **Motivos de no realizada:** dos listas en Operación › Otros catálogos: "Recolección no realizada" para las recolecciones y "Entrega no realizada" para las entregas y las demás visitas (convenio, insumos, traspaso). El chofer solo ve la lista de su tipo de visita, o escribe el motivo. Confirmado con CleanCom el 24 de diciembre de 2026.
- **Recolección no realizada:** el chofer registra motivo y foto; la recolección se reprograma al siguiente día con cupo de su zona desde mañana y queda en el historial. No cuenta como intento fallido de entrega.
- **No se entregó:** el chofer registra motivo y foto. El pedido se reprograma a la siguiente fecha disponible de su zona y se avisa a oficina y al invitado. **Sin límite de intentos**; cada intento queda en el historial y el pedido aparece en el filtro de intentos fallidos.
- **Atraso:** un pedido está atrasado si pasa los días permitidos de su etapa o si su fecha de entrega ya pasó. La tarjeta muestra semáforo antes de vencerse.
- **Entrega parcial:** si hay tickets listos y otros no, oficina decide entregar lo listo o esperar.
- La columna Entregado del tablero muestra los últimos 7 días.

## Planta

- Los tickets llegan del POS con folio, línea de servicio y prendas. Mientras se define la conexión con el POS, planta los captura a mano en Tickets en planta. El folio es único entre tickets activos.
- El primer ticket pasa el pedido a En planta; un pedido Listo o más adelante no recibe tickets hasta regresarlo a En planta con motivo.
- Un ticket capturado por error se da de baja con motivo, solo mientras está en proceso.
- Planta marca cada ticket como listo escaneando o escribiendo el folio.
- El atraso de un ticket se mide contra los días de proceso de su línea de servicio.
- Un comentario de atraso tiene motivo de catálogo opcional y texto libre; aparece en Pedidos.

## Cobro

- El cobro oficial se registra en el POS. En la app el chofer registra lo que cobró en cada entrega.
- **Total a cobrar:** cada prenda del pedido elegida de la lista de Precios, al precio del día que se agendó, por lo que el chofer **recibió** en la recolección (mientras no se cierra la recolección, por lo elegido). Sin descuentos de promociones. Sin prendas de la lista no hay total. Ejemplo: eligió 3 camisas a $89 y el chofer recibió 2 → total a cobrar $178. Llega en la parada de entrega de la ruta del chofer y en la ficha del pedido. Confirmado con CleanCom el 24 de diciembre de 2026.
- **Pago en la entrega (obligatorio):** la entrega de un pedido no se cierra sin el pago: una o varias formas de pago (hasta 5, cada una una vez) con su monto mayor a $0. Al elegir una forma, la app la llena con lo que falta del total. Ejemplo: total $419.50, $200 en efectivo y $219.50 con tarjeta de crédito. Un pedido que el invitado ya pagó por transferencia se cierra con la forma **Transferencia** y su monto.
- **Qué visita lleva cobro:**
    - **Traspasos e insumos** (paradas fijas de esas categorías): nunca; la app no muestra el pago y el API lo rechaza ("Esta visita no lleva cobro."). Tampoco los traslados ni las recolecciones sin pedido.
    - **Recolección de un pedido:** opcional, es el **pago anticipado** cuando pasa el chofer (cuenta en el KPI "Cobro anticipado"). Puede ser todo o una parte.
    - **Entrega de un pedido (contra entrega):** obligatorio mientras falte por cobrar. El chofer ve "Ya pagó $100 en la recolección" y lo que falta. Ejemplo: total $178, pagó $100 al recoger → falta $78, obligatorio. Si al recoger pagó todo (o el pedido no tiene total de la lista y pagó algo), en la entrega es opcional.
    - **Entrega de una parada fija de cliente o convenio** (sin pedido): opcional.
    - Confirmado con CleanCom el 24 de diciembre de 2026.
- **Cobro distinto:** si la suma cobrada en la entrega, más lo cobrado en la recolección, no es el total a cobrar, queda en el historial del pedido ("Cobró $180 más $100 en la recolección de $178 (sobran $102).") y llega a la campana de oficina el aviso **"Cobro distinto"** (grupo Invitados). Sin total no se compara.
- **Formas de pago:** catálogo en Operación › Otros catálogos (nombre, orden, activa). De inicio: Efectivo, Tarjeta de crédito, Tarjeta de débito, CoDi y Transferencia; la antigua "Tarjeta" queda inactiva y los cobros que ya la tenían la conservan. El chofer solo elige y declara las activas (llegan con su ruta, para trabajar sin señal); una que se desactiva deja de ofrecerse, pero sigue en el corte de caja si alguna fuente tiene monto en ella. Una promoción puede pedir una forma de pago. Confirmado con CleanCom el 24 de diciembre de 2026.
- El corte de caja compara lo declarado por el chofer contra lo registrado en las visitas y contra el POS, y marca diferencias.
- Al cerrar el turno el chofer declara cuánto trae por cada forma de pago activa (y por una inactiva que haya anotado en sus visitas) y una nota opcional. La app le muestra lo que anotó en sus visitas por forma de pago, para que cuadre. La forma que deja vacía cuenta como $0. Queda un corte de caja por turno (`CorteCaja`); oficina lo revisa y cierra en Evidencias y caja.
- **Diferencias:** por forma de pago, declarado menos lo anotado en las visitas, y declarado menos el POS. Negativa = falta dinero. Ejemplo: anotó $350 en efectivo, declaró $330 y el POS dice $350 → −$20 contra las visitas y −$20 contra el POS. Una forma sin monto del POS no se compara contra el POS.
- **Monto del POS:** mientras no se conecta el POS, oficina lo captura al cerrar el corte (opcional por forma de pago).
- **Cierre:** solo se cierra un corte ya declarado (turno cerrado). Con cualquier diferencia, oficina debe anotar qué pasó. Al cerrar queda el folio `CC-AAAAMMDD-RUTA` (ejemplo: `CC-20261126-F`), quién lo cerró y cuándo, y lo anotado en las visitas en ese momento. Un corte cerrado no cambia, salvo que se reabra.
- **Reabrir un corte** (solo roles con el permiso especial "Reabrir un corte de caja cerrado"): se escribe por qué. Vuelve a "Por revisar", pierde el folio hasta cerrarse otra vez y se compara de nuevo contra las visitas; conserva los montos del POS y las notas para corregirlos. Queda quién lo reabrió, cuándo y por qué (la última vez).
- **Cerrar el turno desde oficina** (solo roles con el permiso especial "Cerrar el turno de un chofer desde oficina"): si el chofer dejó su turno abierto, oficina captura lo que entregó por forma de pago, el kilometraje final si lo sabe y por qué lo cierra (obligatorio). Pide confirmar un turno largo o paradas sin cerrar. Queda quién lo cerró; el corte pasa a "Por revisar" y el chofer ya no puede trabajar las paradas de ese día. Sin kilometraje, el de la unidad no cambia.
- **Visitas fuera de radio:** una foto tomada a más de `Gps.ToleranciaMetros` de la parada, o una llegada confirmada fuera de radio, se marca en Evidencias y caja.

## Turno del chofer

1. **Inicio de turno:** el chofer hace el checklist de inicio con sus fotos (ver [Checklist del turno](#checklist-del-turno)) y anota el kilometraje del tablero de su unidad. Sin checklist completo no puede iniciar. La unidad la asigna oficina a la ruta ese día (Panel del día o Rutas); si no asignó ninguna, el chofer sale con su **unidad habitual** (Usuarios › Operadores), siempre que esté activa, en servicio y ninguna otra ruta la tenga asignada ese día. Lo que asigne oficina manda sobre la habitual. Al iniciar turno la unidad queda fija en el día, y de ahí salen la placa de los avisos, el checklist y el kilometraje. Una unidad es la habitual de un solo chofer activo. El chofer no la elige, y sin ninguna de las dos no puede iniciar turno. Ejemplo: Juan tiene como habitual la NY9050C y oficina no asignó unidad a su ruta → inicia turno con la NY9050C; si ese día oficina le dio la NY9050C a la ruta B, Juan no puede iniciar hasta que le asignen otra. La app muestra como aviso, sin bloquear, si la unidad está fuera de servicio o tiene falla abierta o documentos vencidos.
2. **El turno es obligatorio:** las acciones sobre las paradas de hoy (en camino, llegué, fotos, firma, cerrar visita, no realizada) solo se aceptan entre "Iniciar turno" y "Cerrar turno". Una acción de otro día que llega tarde (sin señal) no se revisa.
3. **El kilometraje nunca baja.** El inicial no puede ser menor que el último de la unidad. Ejemplo: la unidad va en 45,200 km; 45,150 se rechaza y 45,210 se acepta.
4. **Posible error de captura:** si el inicial supera en más de `Unidad.KmMaximoPorTurno` al último de la unidad, la app pide confirmar. Ejemplo: de 45,200 a 452,100 (un dígito de más) pide confirmar; de 45,200 a 45,600 no. Una unidad sin kilometraje registrado (0) acepta cualquier valor.
5. **Fin de turno:** el chofer hace el checklist de cierre con sus fotos. El kilometraje final no puede ser menor que el inicial. Pide confirmar, en un solo mensaje, si el turno pasó de `Unidad.KmMaximoPorTurno` (ejemplo: de 45,200 a 46,000 son 800 km) o si quedan paradas sin cerrar. Ejemplo normal: de 45,200 a 45,268, sin paradas abiertas, cierra sin preguntar.
6. El kilometraje de la unidad se actualiza con el inicial y el final, y solo sube: una lectura vieja que llega tarde (sin señal) no lo baja.
7. Un turno se inicia y se cierra una sola vez. El reenvío de la misma acción (sin señal) responde sin error y no duplica.
8. **Ubicación:** la app la manda solo desde que inicia el turno hasta que lo cierra.
9. **Falla de la unidad:** el chofer la reporta con gravedad (baja, media o alta), descripción y foto opcional, sobre la unidad de su ruta ese día. Queda abierta en la bitácora de la unidad (Unidades) hasta que oficina la marca resuelta, y cuenta en los avisos al asignar la unidad.

## Checklist del turno

Al iniciar y al cerrar su turno, el chofer revisa la unidad con un checklist en la app.

1. **Puntos:** se editan en Operación › Checklist del chofer, sin desarrollo. Cada punto tiene nombre, ayuda opcional, orden, si se pide al iniciar, al cerrar o en los dos, si pide foto y con qué cámara. Los 12 iniciales se piden al iniciar y al cerrar, todos con foto:
   - Tablero con el kilometraje
   - Nivel de gasolina
   - Testigos del tablero
   - Estado de la cabina (asientos, palanca)
   - Estado de la caja (vacía)
   - Frente con las placas visibles
   - Costado derecho
   - Costado izquierdo
   - Trasero con la placa
   - Estado de las llantas
   - Reporte de desperfectos
   - Selfie con el uniforme visible y presentable (cámara frontal)

   Un punto que se quita deja de pedirse; los turnos que ya lo contestaron lo conservan con el nombre que tenía.
2. **Cada punto:** Bien o Con problemas, comentario (obligatorio si tiene problemas) y foto. Las fotos se toman solo con la cámara, nunca de la galería.
3. **Sin checklist no hay turno:** "Iniciar turno" se rechaza si falta algún punto activo del inicio. Ejemplo: faltan las llantas y la selfie → "Completa el checklist: falta Estado de las llantas y Selfie con uniforme." No se le exige un punto que se agregó después de que el chofer llenó el checklist, por ejemplo mientras esperaba señal.
4. **Cierre:** la app pide el checklist de cierre para cerrar el turno. Si el turno se cierra sin él (por ejemplo, lo cierra oficina), el cierre se acepta y se avisa.
5. **Fotos después:** las respuestas van con "Iniciar turno" o "Cerrar turno" y las fotos se suben detrás, una por una, en la misma cola de la app. Sin señal esperan y se envían solas.
6. **Aviso:** el proceso "Revisar turnos" corre cada 5 minutos y revisa las rutas del día que tienen paradas o turno iniciado:
   - **Inicio:** a la hora de `Ruta.SalidaBase` más `Checklist.ToleranciaMinutos` (9:00 + 20 = 9:20), avisa si el chofer no ha iniciado su turno o si le faltan fotos del checklist de inicio.
   - **Cierre:** a la hora de `Ruta.RegresoMaximo` de la ruta (en sábado, `Ruta.RegresoMaximoSabado`) más `Checklist.ToleranciaMinutos` (18:00 + 20 = 18:20; sábado 14:20), avisa si no ha cerrado el turno, si se cerró sin checklist de cierre (también cuando lo cierra oficina) o si le faltan fotos.
   - El aviso va por correo a `Checklist.CorreosAviso` y a la campana de oficina (quien ve Unidades, Rutas o Panel del día), una sola vez por turno y momento. Dice la ruta, el chofer, la unidad y qué falta. Si el correo no sale (no hay servidor de correo configurado o este falla), el motivo queda en Evidencias y caja.
7. **Dónde lo revisa oficina:** en Evidencias y caja › Checklist, por día y ruta, con cada punto, su comentario y su foto; y en Unidades › Checklists de turno, con los últimos 30 días de la unidad.

## Entregas en sucursal

Entre el invitado y planta, la ropa pasa por una sucursal. El chofer recolecta con el invitado y deja el pedido en una sucursal (por ejemplo, Leones). Para entregarlo, lo recoge de una sucursal o tienda y lo lleva al invitado. En las cuatro entregas queda evidencia con foto.

1. **Con el invitado:** la recolección y la entrega ya piden foto según `Visita.FotoObligatoria` (ver [Pedidos](#pedidos)).
2. **Sucursal:** cualquier lugar activo de Operación › Lugares (la base, una bodega o una tienda). El chofer la elige al registrar.
3. **Por pedido:** el chofer registra cada pedido por separado, con sus fotos y notas opcionales ("bolsa abierta", "falta una prenda"). No firma nadie de la sucursal: bastan las fotos del chofer.
4. **Fotos:** solo con la cámara, nunca de la galería. Se suben antes de registrar, como las de una visita. Con `Sucursal.FotoObligatoria` activo, no se registra sin al menos una foto. Ejemplo: "Toma la foto de cómo entregas el pedido en la sucursal."
5. **Quién trae el pedido:** la ropa viaja en la unidad de la ruta. El chofer solo recolecta y entrega lo de su ruta; si debe atender un pedido de otra ruta, oficina se lo asigna en la web. El chofer de una ruta trae un pedido si lo último que pasó con él en esa ruta fue que lo recolectó o lo recibió de una sucursal. Deja de traerlo al entregarlo en sucursal o al invitado. Una entrega no realizada no cambia nada: lo sigue trayendo y lo regresa a una sucursal.
6. **Entregar en sucursal:** la app lista los pedidos que trae el chofer:
   - los que recolectó su ruta y siguen en Recolectado (el primer ticket del POS indica que ya llegó a planta);
   - los que recibió de una sucursal y no ha entregado.

   No se puede entregar un pedido que no trae: "Este pedido no lo traes tú: no lo recolectaste ni lo recibiste de una sucursal."
7. **Recibir de sucursal:** la app lista los pedidos de las entregas pendientes de hoy de su ruta que todavía no trae. No se recibe dos veces: "Ya traes este pedido."
8. **Una vez al día:** cada pedido se registra una vez por ruta del día y por tipo (entregar o recibir).
   - **Entregar al invitado:** la entrega se cierra como realizada solo si el chofer registró que recibió el pedido de una sucursal. Si no: "Primero registra en Sucursal que recibiste el pedido 12; sin eso no se puede cerrar la entrega." Como no realizada sí se puede cerrar.
   - **Cerrar el turno:** solo cuando dejó en sucursal lo que recolectó ese día. Si no: "Antes de cerrar tu turno, registra en Sucursal que dejaste lo que recolectaste: pedido 12 (Ana López)." No lo bloquean lo recolectado otro día ni lo recibido de una sucursal que no se entregó (siguen en la lista). El cierre que hace oficina no se bloquea.
9. **Turno:** solo con el turno abierto, como las visitas. Sin señal se guarda en el teléfono y se envía solo, con la hora en que pasó.
10. **Las etapas no cambian:** el pedido sigue pasando a En planta con el ticket del POS y a Entregado al cerrar la entrega. La sucursal queda en el historial del pedido, por ejemplo "Entregó en sucursal Leones (13:40, 2 fotos): Bolsa cerrada".
11. **Dónde lo revisa oficina:** en la ficha del pedido (Pedidos), sección **Sucursal**: qué pasó, día, sucursal, ruta, hora, distancia a la sucursal, notas y fotos.

## CRM

### Frecuencia y estatus

- **Frecuencia** de un invitado: mediana de días entre sus servicios. Oficina puede fijar una frecuencia manual.
- **Le toca (fecha):** último servicio + frecuencia. La visita sugerida es el siguiente día de visita de su zona a partir de esa fecha.

| Estatus | Regla |
| --- | --- |
| Prospecto | Sin servicios |
| Nuevo | Primer servicio en los últimos `Crm.DiasNuevo` días |
| Activo | Pide con su frecuencia normal |
| Le toca | Su fecha "le toca" ya llegó o llega antes de su próxima visita de zona |
| En riesgo | Ya tuvo servicio y lleva `Crm.FactorEnRiesgo` veces su frecuencia sin pedir |
| Inactivo | Más de `Crm.DiasInactivo` días sin servicio |

El estatus se recalcula cada noche y guarda el "por qué" en texto ("pide cada 7 días; su último servicio fue hace 9"). Oficina puede fijar un estatus manual.

Cómo se guarda (en el API): cada invitado tiene su estatus calculado en `crm_snapshots`, con su frecuencia, último servicio, fecha "le toca", visita sugerida, zona y días de visita. La lista del CRM, sus conteos y "Llamar hoy" filtran, ordenan y paginan en SQL sobre eso. Un estatus guardado se vuelve a calcular antes de leer si es de otro día, o si después cambió el invitado, uno de sus pedidos o direcciones, las zonas o sus días de visita, las rutas o la configuración `Crm.*`. Un proceso corre al iniciar el API y cada noche a las 00:05 y los calcula todos, para que la primera consulta del día no espere. El estatus manual de oficina no se guarda ahí: se toma del invitado al leer, así que un cambio aplica de inmediato. La ficha calcula su invitado al momento.

### Lista "Llamar hoy"

Invitados Le toca o En riesgo cuya ruta pasa mañana por su zona, excluyendo a quien tenga `ProximoContacto` futuro o haya pedido no ser contactado.

**Reactivación:** los perdidos que oficina manda desde Clientes y fuentes entran a "Llamar hoy" sin importar su estatus ni su zona (con la etiqueta "Reactivación"), hasta que se registra un contacto con ellos. También respetan `ProximoContacto` futuro y "no contactar".

### Registro de contacto

Si no se indica fecha para volver a contactar: mañana si no contestó, en 3 días si pidió que le llamaran, en 3 semanas si dijo que no por ahora (días configurables: `Crm.DiasNoContesto`, `Crm.DiasLlamarDespues`, `Crm.DiasNoPorAhora`). "No contactar" marca al invitado: sale de "Llamar hoy" y de campañas. "Agendó" no programa seguimiento.

### Clientes y fuentes

| Término | Definición |
| --- | --- |
| Nuevo | Su primer pedido cae en el periodo |
| Recurrente | Su pedido anterior fue hace 120 días o menos |
| Recuperado | Vuelve tras más de 120 días sin pedir |
| Perdido | Cumple más de 120 días sin pedir dentro del periodo |
| Activo al cierre | Pidió en los 120 días previos al cierre del periodo |

El periodo en curso se marca como parcial y se compara contra los mismos días del periodo anterior.

Cómo se calcula (semana 7, en el API):

1. **Los 120 días son `Crm.DiasInactivo`**, los mismos del estatus Inactivo del CRM: más de 120 días sin pedir es perdido.
2. **Pedido (servicio):** un pedido no cancelado, en su fecha de recolección, hasta hoy; el mismo que usa el CRM. Sin tiendas internas. El tipo "convenios" junta convenio y empresa.
3. **Cada invitado atendido cuenta una sola vez:** nuevo si su primer pedido cae en el periodo; si no, se mira el pedido anterior al primero del periodo: 120 días o menos → recurrente, más → recuperado. Ejemplo: pidió el 13 de julio y el 10 de noviembre (120 días) → recurrente; si el primero fue el 12 de julio (121 días) → recuperado.
4. **Perdido:** el día que cumple más de 120 días sin pedir (último pedido + 121 días) cae en el periodo y no ha llegado después. Ejemplo: último pedido el 1 de julio → perdido el 30 de octubre. Un invitado puede ser perdido y recuperado en el mismo periodo (perdido el 12 de noviembre, vuelve el 20).
5. **Activo al cierre:** un pedido en los 120 días hasta el cierre (hoy, si el periodo sigue abierto). Ejemplo al 26 de noviembre: pidió el 29 de julio → activo; el 28 de julio → no.
6. **Comparación:** el periodo en curso (hasta hoy) contra los mismos días desde el inicio del anterior; un periodo cerrado contra el anterior completo. Ejemplo: 1 al 26 de noviembre contra 1 al 26 de octubre.
7. **Venta:** importe de los tickets (POS; mientras tanto los de Tickets en planta) capturados en el periodo, de pedidos no cancelados. Venta de nuevos: la de los nuevos del periodo. Ticket promedio: venta entre tickets con importe. % de la venta: venta de la fuente entre la del periodo.
8. **Fuente:** "Cómo nos conoció" del invitado sin la campaña que el sistema actual escribe después de « · »; "Sin capturar" si no tiene. Ejemplo: "Marketing digital (Meta / Instagram / Facebook) · Buen Fin" → "Marketing digital (Meta / Instagram / Facebook)".9. **Retención por generación:** los nuevos de cada mes (primer pedido en ese mes) y cuántos volvieron a pedir dentro de 30, 60 y 90 días de su primer pedido. Solo cuentan en la base quienes ya cumplieron esos días o ya volvieron. Ejemplo: primer pedido el 3 de septiembre y el segundo el 28 → repite a 30, 60 y 90 días.
10. **Mandar perdidos a "Llamar hoy":** ver Reactivación en la lista "Llamar hoy".
11. **Nuevos de marketing digital:** nuevos del periodo cuya fuente está marcada como "marketing digital" en el catálogo "Cómo nos conoció" (Operación › Motivos). La tabla por fuente marca esas fuentes como "Digital".

### Valor del invitado

En la ficha: **gasto total** (importe de sus tickets de pedidos no cancelados), **tickets**, **ticket promedio** (gasto entre tickets con importe; vacío sin tickets) y servicios, primero y último, con la misma definición de servicio del CRM.

### Duplicados y cuenta de la app

- **Duplicado:** otro invitado activo que comparte un teléfono (WhatsApp u otro teléfono), comparado ya normalizado a 10 dígitos. Ejemplo: 5512345678 y "+52 1 55 1234 5678" son el mismo.
- **Al capturar o editar** un invitado se avisa mientras se escribe si su WhatsApp u otro teléfono ya es de otro invitado activo. El mismo WhatsApp no se puede guardar (es con lo que entra a la app): se usa la ficha que ya existe. Compartir cualquier otro teléfono solo avisa, porque una familia u oficina puede compartirlo. Ejemplo: capturar el WhatsApp 5512345678 cuando Ana lo tiene como WhatsApp → no se guarda; cuando Ana lo tiene como otro teléfono → aviso.
- **Fusionar** (solo SuperUser y Administración; no se deshace): el invitado de la ficha se queda y recibe los pedidos, direcciones, contactos, beneficios, avisos y dispositivos del duplicado. Conserva sus datos y toma del duplicado lo que le falta: otro teléfono (el WhatsApp del duplicado si es distinto), correo, cómo nos conoció, campaña y cuenta de la app; las observaciones se juntan y "no contactar" se suma. El duplicado queda con baja lógica y la nota "Fusionado con el invitado …". Ejemplo: principal 5512345678 sin correo, duplicado 5587654321 con correo → el principal conserva 5512345678 y recibe 5587654321 como otro teléfono y el correo. No se fusionan dos invitados que tienen cuenta de la app.
- **Estado de la cuenta de la app:** Sin app (nunca entró ni se le invitó), Invitado (oficina le mandó la invitación y no ha entrado), Activa y Bloqueada. Último acceso: la última vez que inició sesión o renovó su sesión.
- **Invitar a la app:** arma el WhatsApp con `AppInvitado.MensajeInvitacion` y guarda la fecha; no se invita a quien ya tiene cuenta ni a quien pidió no ser contactado. Oficina lo manda desde su WhatsApp.
- **Bloquear acceso:** desactiva su usuario y revoca sus sesiones; la app responde "Tu cuenta está bloqueada. Escríbenos por WhatsApp para ayudarte." Desbloquear lo regresa.

### Acceso a la app del invitado

1. **Registro con código:** la primera vez entra con su celular y un código por WhatsApp (`Acceso.Codigo*`). Al terminar crea un PIN de 4 números; quien ya tenía cuenta antes del PIN lo crea la siguiente vez que entra con código.
2. **Sesión abierta:** la app no vuelve a pedir nada hasta que el invitado toque "Cerrar sesión" o deje de usarla `Acceso.SesionDias` (90) días; cada uso los vuelve a contar. Un servidor que se reinicia o falla no cierra la sesión; solo una sesión vencida o revocada.
3. **Entrar con PIN:** con su celular y su PIN, sin código. El celular queda recordado en el teléfono, así que después solo se pide el PIN. Un celular que no existe o no tiene PIN recibe la misma respuesta que un PIN equivocado ("Celular o PIN incorrectos."), para que nadie sepa quién es cliente.
4. **PIN válido:** 4 números, que no sean el mismo repetido ni una serie seguida. Ejemplos: 2580 y 1357 sí; 1111, 1234 y 9876 no.
5. **Bloqueo:** cada PIN equivocado seguido cuenta y dice cuántos intentos quedan ("Te quedan 4 intentos."). Al llegar a `Acceso.PinIntentos` (5) el PIN se bloquea, ni el correcto abre, y solo se entra con código. Un PIN correcto o un código válido vuelven a contar desde cero.
6. **¿Olvidaste tu PIN?:** manda un código; si es válido se borra el PIN anterior y crea uno nuevo, sin pedir el anterior. Ejemplo: PIN 2580 bloqueado → código → PIN 4821; después 2580 ya no entra y 4821 sí.
7. **Cambiar el PIN:** desde Mi cuenta, con el PIN actual (cuenta para el bloqueo igual que al entrar).
8. **Huella o Face ID:** opcional por teléfono, desde Mi cuenta o al crear el PIN. Se confirma el PIN y el teléfono lo guarda en su almacenamiento seguro; al abrir la app pide la huella o la cara y entra con ese PIN. Si el PIN cambió en otro teléfono, se apaga y pide escribirlo.
9. **Seguridad:** del PIN solo se guarda su hash. Entrar con PIN tiene el mismo límite por IP que el código (10 por minuto). Una renovación de sesión que llega con un token ya usado cierra todas las sesiones del usuario, salvo si llega dentro del minuto siguiente: eso es la app que se cerró mientras renovaba, y solo termina esa sesión.

### Documentos legales

1. **Cuáles:** aviso de privacidad y términos y condiciones. Los exige la ley (el aviso) y las tiendas de apps (el aviso, con una liga pública); los términos protegen a CleanCom en reclamos.
2. **Versiones:** cada cambio se publica como versión nueva en Operación › Documentos legales; las anteriores se conservan y no se editan. La app y las páginas públicas (`/aviso-de-privacidad`, `/terminos-y-condiciones`) muestran la más reciente.
3. **Borradores:** el primer arranque publica como versión 1 los borradores del sistema, con lo que falta por llenar entre corchetes ([RAZÓN SOCIAL]), mientras el área legal entrega los textos finales.
4. **Aceptar:** antes de usar la app el invitado lee y acepta las versiones vigentes, con una casilla por documento; se guarda qué versión aceptó y cuándo. Una versión publicada con "Pedir que lo acepten otra vez" se vuelve a pedir al abrir la app; una errata corregida no. Ejemplo: aceptó la v1; la v2 corrige una errata → no se le pide nada; la v3 agrega una finalidad (pide aceptar otra vez) → se le pide la v3. Quien se registra después de la v2 acepta la v2.
5. **Solo versiones vigentes:** aceptar una versión que ya fue reemplazada responde "Ese documento ya cambió. Vuelve a abrirlo para leer la versión actual."

### Eliminar la cuenta

1. **Desde la app:** Mi cuenta › Eliminar mi cuenta, con confirmación. Sin la app, la página pública `/eliminar-cuenta` explica cómo pedirlo (lo exige Google Play).
2. **Pedidos en curso:** no se puede mientras tenga un pedido que no esté entregado ni cancelado ("Tienes un pedido en curso. Cuando te lo entreguemos (o si lo cancelas) podrás eliminar tu cuenta.").
3. **Anonimizar, no borrar:** nada se borra de la base. Se borran el nombre (queda "Cuenta eliminada"), WhatsApp, otro teléfono, correo, observaciones, la calle, números, referencias, etiqueta y ubicación de sus direcciones, las notas para el chofer y de las visitas de sus pedidos, las notas de sus contactos del CRM, el texto y teléfono de sus avisos, sus dispositivos de notificaciones y su PIN y foto. En los avisos de oficina y notas de sus pedidos se cambia su nombre por "Cuenta eliminada" y sus teléfonos por "(dato eliminado)". En la bitácora, los valores de su ficha, direcciones y usuario, y las notas de sus pedidos, quedan como "(dato eliminado)".
4. **Se conserva sin datos personales:** pedidos, tickets, montos, prendas, beneficios usados, el código postal, colonia, alcaldía y zona de sus direcciones, "¿cómo nos conociste?" y la campaña, para obligaciones fiscales y KPIs. Las fotos de evidencia se conservan (ver pendientes sobre su plazo).
5. **Después:** la ficha queda de baja con la fecha de eliminación, no se le contacta, su sesión se cierra y la cuenta ya no entra. Si el mismo celular se registra otra vez, es un invitado nuevo.

### Tipos de invitado

Cliente final (servicio a domicilio), Convenio, Empresa y Tienda / uso interno, como en la captura de clientes del sistema actual. Las tiendas no cuentan en las métricas del CRM; convenio y empresa sí. Tienda interna no se ofrece al capturar un invitado nuevo.

Al capturar también se guarda **cómo nos conoció**, elegido del catálogo "Cómo nos conoció" (Operación › Catálogos › Motivos, editable; arranca con las 9 opciones del sistema actual), y sus **preferencias de aviso**, una por canal:

| Preferencia | Por omisión | Qué hace |
| --- | --- | --- |
| Push en la app | Sí | Apagada, los avisos de servicio le llegan por WhatsApp aunque tenga la app (si acepta WhatsApp de servicio) |
| WhatsApp de servicio | Sí | Avisos de sus pedidos (agendada, en camino, listo…) cuando no van por push |
| WhatsApp de promociones | No | Meta exige que acepte los mensajes de marketing; lo usarán las campañas, que además dejan fuera a quien pidió "No contactar" |

Ejemplo: tiene la app, apaga los push y acepta WhatsApp de servicio → su recolección agendada le llega por WhatsApp. Con push y WhatsApp de servicio apagados el aviso se registra como omitido ("Apagó los avisos push y por WhatsApp."). Las preferencias son distintas de "No contactar" del CRM, que lo saca de llamadas y campañas. Oficina las cambia al capturar o editar al invitado; el invitado, en Mis datos de la app. Guardar sin mandar push o promociones (versiones anteriores de la app) conserva lo que tenía.

## Promociones

| Programa | Para quién | Meta de canje |
| --- | --- | --- |
| Sellos de Promociones Cruzadas | Invitados recurrentes | 40% o más |
| Cuponera de Bienvenida | Invitados nuevos (al cerrar su primer servicio) | 30% o más |
| Campañas | Segmentos del CRM por ruta y estatus | Por campaña |

- Un solo sello no debe pasar del 30% de los otorgados; se avisa antes de seguir dándolo.
- Campañas: no se envían a quien pidió no ser contactado ni a quien ya tiene el beneficio.
- Cada beneficio tiene un código único. El chofer y oficina lo marcan como usado; el descuento se aplica en el POS.
- Cuponera: líneas Tintorería, Lavandería, Planchaduría, Sastrería y Calzado, vigencia de 60 días; un cupón inactivo no se entrega.

Cómo funciona (semana 6):

1. **Promoción con reglas estructuradas:** programa, línea del descuento, tipo (porcentaje, monto o artículo gratis), valor, mínimo del ticket, forma de pago, acumulable, condición en texto y vigencia en días. El descuento lo aplica el POS; el sistema entrega, aparta y marca los beneficios.
2. **Cuponera al primer servicio:** al cerrarse la recolección del primer servicio de un invitado (el chofer la cierra, o oficina pasa el pedido de Agendado a otra etapa), recibe un cupón de cada promoción de cuponera activa. Cada cupón es de una línea.
3. **Sellos con condición:** del segundo servicio en adelante, al cerrarse la recolección recibe cada sello activo cuya línea "se da al cerrar un servicio de" esté en el pedido (o sin línea: cualquier servicio). No se repite mientras tenga uno de esa promoción sin usar y vigente. Oficina también puede dar un sello o cupón a mano desde la ficha del invitado.
4. **Código único** del tipo `CC-7KQ4-M2XP` (sin letras que se confundan); nunca se reutiliza.
5. **Vigencia:** se puede usar hasta el día de entrega más los días de la promoción. Ejemplo: entregado el 24 nov con 60 días → hasta el 23 ene. Un sello puede valer, en cambio, **hasta la entrega del pedido** que lo dio (los de la demo: "entregar un edredón al recibir este pedido"): vence el día de entrega de ese pedido y se mueve si oficina cambia la entrega; mientras la entrega no esté programada no tiene fecha. Dado a mano, va con el pedido en proceso del invitado (si no tiene uno, no se puede dar).
6. **Apartar:** al pedir el servicio (app o Agendar) se eligen beneficios disponibles; deben vencer en o después del día de recolección, ser de una línea del pedido y, si son varios, todos acumulables. Quedan apartados para ese pedido.
7. **Usar:** quedan usados al cerrarse la recolección del pedido. Oficina puede marcar uno como usado con su código; uno usado o vencido no se vuelve a usar.
8. **Liberar:** si el pedido se cancela o se da de baja, sus beneficios apartados regresan al invitado.
9. **Tiendas internas** no reciben beneficios.
10. **Tope de un sello:** si un sello pasa de `Promociones.TopeSello` de los sellos otorgados, Promociones lo marca y al darlo a mano se avisa; se sigue pudiendo dar.

## Precios y cotización

Pantallas: [Precios](pantallas/oficina/precios.md) y [Responder rápido](pantallas/oficina/responder-rapido.md); en la app del invitado, la pestaña Precios.

1. **Grupos = líneas de servicio.** Cada grupo de la lista es una `LineaServicio` con ícono y orden; sus prendas son `Precio` (nombre, monto, por pieza o por kg). Quitar un grupo da de baja la línea.
2. **Lista original:** "Lista original 2026 AA" (la de la demo). Se carga sola la primera vez que el API arranca sin precios y con "Regresar a la lista original". Liga cada grupo con la línea del mismo nombre o de su nombre anterior (Planchaduría → Planchado, Calzado → Calzado (7shoes)).
3. **Cotizar** (`POST /precios/cotizar`): suma cantidad × precio de cada prenda. Por pieza, cantidades enteras; por kg, con decimales. Cada cantidad entre 0 y 999 (sin incluir el 0). Las prendas repetidas se juntan.
4. **Un descuento a la vez:** una promoción activa de tipo **porcentaje o monto** (los demás tipos no se pueden cotizar), o un descuento a mano: porcentaje de más de 0 a 100, o monto mayor que 0.
5. **Promoción de una línea:** descuenta solo el subtotal de esa línea. Si la cotización no la incluye, o no llega a su mínimo, no descuenta y lo dice. Ejemplos:
   - 2 camisas de Tintorería ($89) y 3.5 kg de Lavandería por kilo ($69) → subtotal $419.50; con "Lavado 20%" (Lavandería) el descuento es $48.30 (20% de $241.50) y el total $371.20.
   - 2 camisas de Tintorería con "Tenis $50" (Calzado (7shoes)) → sin descuento: "Tenis $50 es para Calzado (7shoes) y la cotización no la incluye."
   - 2 camisas ($178) con una promoción desde $300 → "Bienvenida aplica desde $300; la cotización suma $178."
6. **Monto:** nunca pasa del subtotal al que aplica (el total no queda negativo).
7. **Prendas** de la cotización = suma de las cantidades por pieza (los kilos no cuentan). Es lo que pasa a "Prendas aproximadas" al agendar.
8. **Texto para WhatsApp:** "*Cotización CleanCom*", una línea por prenda ("2 × Camisa / blusa: $178", "3.5 kg de Lavandería por kilo: $241.50"), subtotal y descuento si hay, "*Total: $x*" y la nota `Cotizacion.Nota`.
9. **Invitado:** ve los grupos con prendas, sin promociones, y cotiza sin descuentos (400: "Los descuentos se aplican al recibir tu pedido.").

### Prendas del pedido

Al agendar (Agendar o "Pedir servicio" en la app) se pueden elegir **prendas de la lista de Precios**. Es opcional: sin prendas todo sigue igual (líneas y prendas aproximadas a mano).

1. Cada prenda **marca su línea** de servicio; las líneas elegidas a mano se quedan. Ejemplo: Tintorería a mano más 3 camisas de Planchado y 4.5 kg de Lavandería → Tintorería, Planchado y Lavandería.
2. **Prendas aproximadas:** si se escriben, mandan; si se dejan vacías, son las **piezas** elegidas (los kilos no cuentan). En el mismo ejemplo: 3 camisas + 2 pantalones y 4.5 kg → 5 prendas aproximadas.
3. Se guardan **con el pedido** con nombre, cantidad y precio **del día que se agendó**: si después cambia la lista de Precios, el estimado no se mueve. Quitar una línea al agendar quita sus prendas.
4. Es un **estimado sin descuentos**; el ticket real lo hace planta (o el POS). El chofer ve las prendas en la recolección ("3 × Camisa / blusa", "4.5 kg de Lavandería por kilo"); oficina en el detalle del pedido y el invitado en su seguimiento, con el total estimado.
5. Hasta 100 renglones por pedido; cada prenda debe estar activa en la lista.
6. **Prendas recibidas (checklist del chofer).** Al cerrar la recolección de un pedido con prendas, el chofer marca lo que de verdad recibió de cada una; la app empieza con lo elegido. Confirmado con CleanCom el 24 de diciembre de 2026.
    - Las prendas por **pieza** se cuentan (0 a 500, piezas completas). Las de **kilo** solo se marcan "Recibido" o "No se recibió": el chofer no pesa en la puerta.
    - Sin revisar todas las prendas de la lista no se cierra la recolección. Las **prendas recogidas** (total) siguen siendo obligatorias y no pueden ser menos que las piezas marcadas; las que pasen de la lista cuentan como "fuera de la lista" (no se cuentan si se recibieron kilos, porque sus piezas no se cuentan una a una).
    - **Diferencias:** una pieza con otra cantidad ("Camisa / blusa: recibió 2 de 3"), un kilo no recibido ("Lavandería por kilo: no se recibió") y las prendas fuera de la lista ("4 prendas fuera de la lista"). Ejemplo: eligió 3 camisas y el chofer recibe 2 camisas y 6 prendas en total → "Camisa / blusa: recibió 2 de 3; 4 prendas fuera de la lista".
    - Con diferencias, quedan en el historial del pedido ("Diferencias con lo elegido: …"), la ficha marca cada prenda que no coincide y llega a la campana de oficina el aviso **"Prendas distintas"** (grupo Invitados) para que oficina lo confirme con el invitado. Sin diferencias no hay aviso.

### ¿Llegamos?

`GET /responder/llegamos?q=` busca en la **Cobertura** activa (de zonas activas). Un CP se busca exacto; si no es CP, por parte del nombre de la colonia (al menos 3 letras). Da un resultado por CP y zona, hasta 6:

- **Cubierto:** días de visita de la zona (con los de su núcleo) y la próxima fecha del motor de agenda (la misma de `/agenda/disponibilidad` con esa zona), más dos fechas con lugar. Texto: "¡Sí llegamos a La Otra Banda (CP 01090)! Pasamos miércoles y sábado. La próxima visita es el miércoles 16 de diciembre, o el sábado 19 de diciembre."
- **No cubierto:** "Por ahora no llegamos al CP 54690." (o "a {texto}" si se buscó una colonia).
- Más de tres colonias en un CP se resumen: "A, B y 4 colonias más (CP …)".


## Avisos al invitado

| Evento | Canal |
| --- | --- |
| Recolección agendada | Push si tiene app y acepta push; si no, WhatsApp de utilidad si lo acepta |
| Cambio o cancelación | Igual |
| Chofer en camino (con hora estimada y liga de seguimiento) | Igual |
| Recolección realizada | Igual |
| Prendas en proceso (opcional, hoy inactiva) | Igual |
| Entrega confirmada | Igual |
| Entrega en camino y entregado | Igual |
| Encuesta NPS | Al entregar |
| Código de verificación | WhatsApp de autenticación; SMS de respaldo |

El envío manual por WhatsApp Web se conserva como respaldo si el envío automático falla.

Cómo funciona (semana 6, modo de prueba):

1. **Eventos:** recolección agendada (oficina o app), cambio de día (el invitado, oficina, o el chofer no la hizo), pedido cancelado, chofer en camino (recolección), recolección realizada (el chofer la cierra, u oficina pasa el pedido de Agendado a otra etapa), prendas en proceso (llega a En planta; inactiva), entrega confirmada (al programar o mover la entrega, con fecha y turno), entrega en camino y entregado. La encuesta NPS llega con las encuestas.
2. **Canal:** push si el invitado tiene la app registrada en algún dispositivo; si no, WhatsApp de utilidad solo si acepta avisos por WhatsApp. Sin ninguno, el aviso queda registrado como "No se avisó" con el motivo. Las tiendas internas no reciben avisos.
3. **Plantilla por evento** (WhatsApp y metas): nombre en Meta, texto de WhatsApp con variables `{{1}}`, `{{2}}`… y título y texto del push. Una plantilla inactiva no avisa su evento. Variables: nombre (el primer nombre), fecha ("jueves 26 de noviembre"), turno ("en la mañana"), número de pedido o prendas, según el evento. Los avisos de chofer en camino y entrega en camino llevan, como las apps de viajes, el nombre de pila del chofer (`{{2}}`) y la placa de la unidad del día (`{{3}}`); sin unidad asignada dicen "de CleanCom". Al arrancar, el API pasa a los textos nuevos las plantillas en camino que seguían con el texto anterior sin cambios; las que oficina ya editó se respetan. En la app, el seguimiento muestra además la foto del chofer.
4. **Bandeja de salida:** el aviso se registra con el texto ya armado en la misma operación que lo dispara y un proceso lo envía cada 10 segundos; un proveedor lento nunca frena al chofer ni a oficina.
5. **Repetidos:** el mismo aviso del mismo pedido con los mismos datos dentro de 10 minutos no se repite (doble clic, reenvío). Una fecha distinta sí avisa.
6. **Modo de prueba** (sin cuenta de Meta ni proyecto de Expo): el WhatsApp queda "Por mandar a mano" con el botón "Abrir WhatsApp" (texto escrito) y "Ya lo mandé"; el push queda "Simulado". Al conectar Meta o Expo cambia solo el remitente. Un push cuenta como enviado si llegó al menos a un dispositivo; el dispositivo de una app desinstalada se da de baja y, si ya no queda ninguno, el aviso queda fallido (los siguientes avisos van por WhatsApp). Si un envío real de WhatsApp falla, también queda para mandar a mano.
7. **Avisos a oficina (campana):** cuando el invitado pide un servicio, cambia el día o cancela desde la app, aparece en la campana del menú para quien ve Agendar, Pedidos o Clientes (CRM). Cuando el chofer reporta una falla de la unidad desde la app, aparece para quien ve Unidades, Rutas o Panel del día, con su gravedad, la unidad, la ruta y quién la reportó. Los vencimientos, pagos y servicios de las unidades llegan igual, cada noche (ver [Flota](#flota), punto 9). Cada quien ve solo los suyos y cualquiera lo marca como atendido para todos, uno por uno o todos los que tiene a la vista ("Marcar todos como atendidos", también solo los de un tipo). La campana lista todos los sin atender (hasta 200; el número dice cuántos hay) y aparte los atendidos de los últimos 2 días, con quién y cuándo los atendió.

## KPIs

Cada indicador tiene periodo (diario, semanal o mensual), responsable, rojo, verde y súper verde, y si más o menos es mejor. Las metas tienen vigencia: un cambio no reescribe el semáforo de periodos pasados. Los valores se calculan por proceso programado y se guardan por periodo y ruta.

| Área | Indicador | Cálculo |
| --- | --- | --- |
| Logística | Recolecciones por ruta al día | Recolecciones realizadas / días operados / rutas |
| Logística | Prendas por ticket (fuera de convenio) | Prendas / tickets del POS sin convenio |
| Logística | Cobro anticipado | Pedidos pagados antes de la entrega / pedidos |
| Logística | Clientes nuevos por ruta | Según definición de Nuevo |
| Logística | Clientes atendidos por ruta | Invitados distintos con visita realizada |
| Logística | Tickets firmados | Entregas con firma / entregas |
| Logística | Visitas con foto de evidencia | Visitas con foto / visitas |
| Logística | Pedidos entregados fuera de tiempo | Entregados después de su fecha de entrega |
| Logística | Llegadas a tiempo | Llegadas dentro de ±15 min de la hora estimada / llegadas |
| Logística | NPS | % promotores (9 a 10) − % detractores (0 a 6) |
| Logística | Encuestas respondidas / enviadas | |
| Logística | Toques a clientes por WhatsApp | Mensajes y contactos registrados |
| Logística | Servicios fuera de cobertura | Visitas con dirección fuera de polígono |
| Venta | Ticket promedio | Del POS |
| Venta | Facturación rutas sin convenios (total, F, K) | Del POS |
| Experiencia | Recurrencia | Servicios por invitado en el periodo |
| Logística | Factor de tráfico real (para calibrar, no está en la hoja de KPIs) | Minutos reales de manejo / minutos del motor de rutas con calles libres |

Fuentes externas (HubSpot, pauta y nómina) no se calculan aquí; en fase 2 se cruzan en BigQuery.

Cómo se calcula (semana 7, en el API):

1. **Periodos.** La semana va de lunes a domingo; el mes y el trimestre son de calendario. Las visitas cuentan por el día de su ruta; tickets, avisos y contactos por cuándo se registraron (hora de Ciudad de México).
2. **Cada indicador**, con lo que se muestra en su detalle:
   - *Recolecciones por ruta al día:* recolecciones realizadas / días en que cada ruta cerró alguna visita. Ejemplo: F hizo 18 en 2 días y K 6 en 1 día → 24 / 3 = 8.
   - *Prendas por ticket y facturación sin convenios:* tickets de clientes finales (sin convenio, empresa ni tienda interna). *Ticket promedio:* todos los tickets con importe. Mientras no está el POS, salen de los tickets capturados en Tickets en planta.
   - *Cobro anticipado:* pedidos entregados en el periodo con un cobro de referencia registrado en su recolección / pedidos entregados.
   - *Clientes nuevos:* invitados cuyo primer servicio (recolección de un pedido no cancelado, la misma fecha que usa el CRM) cayó en el periodo.
   - *Clientes atendidos:* invitados distintos con una visita realizada. *Recurrencia:* servicios / invitados distintos que los tuvieron.
   - *Tickets firmados:* entregas realizadas con firma / entregas realizadas. *Visitas con foto:* visitas realizadas con foto / visitas realizadas (sin contar salida, regreso ni comida).
   - *Pedidos entregados fuera de tiempo:* entregados después de la primera fecha de entrega que se les programó (reprogramar no la mueve).
   - *Llegadas a tiempo:* cada "Llegué" contra la hora estimada que se guardó al iniciar el turno, con ± `Parada.ToleranciaLlegadaMinutos`. Al iniciar el turno se guarda la hora estimada de cada parada del plan de ese momento; una parada agregada después guarda la suya cuando el chofer marca "En camino" o "Llegué" en ella. Así, reordenar, optimizar o cambiar `Ruta.FactorTrafico` después no mueve los días pasados. Las visitas de antes de este cambio, sin hora guardada, usan el plan del día como está hoy. El Panel del día sigue comparando contra el plan vigente para avisar atrasos en el momento.
   - *Factor de tráfico real:* para calibrar `Ruta.FactorTrafico`. Cada trayecto del chofer, de "En camino" a "Llegué", contra los minutos que da el motor de rutas con calles libres para ese trayecto, antes del factor. El trayecto empieza donde estaba el celular al marcar "En camino"; sin GPS, en la parada visitada antes (o en Leones). No cuentan los "Llegué" sin "En camino" ni los trayectos que el motor no ubica. El valor es el factor que habría coincidido. Ejemplo: 30 min reales para 10 del motor y 20 para 10 → 50 / 20 = 2.5. En el detalle se ve la hora de salida de cada trayecto, para ver si conviene un factor por franja horaria. Solo hay datos con GraphHopper (con línea recta no hay con qué comparar).
   - *Toques por WhatsApp:* avisos de WhatsApp enviados o mandados a mano, más contactos del CRM por WhatsApp.
   - *Servicios fuera de cobertura:* visitas realizadas a direcciones fuera de todo polígono de zona activo.
   - *NPS y encuestas:* sin datos hasta que la app del invitado mande la encuesta.
3. **Por ruta:** el mismo cálculo con las visitas, tickets o pedidos de cada ruta (la de la zona de la dirección del pedido). Un contacto del CRM no tiene ruta: cuenta solo en el total.
4. **Semáforo:** súper verde si alcanza la súper verde, verde si alcanza la verde y rojo si no la alcanza ("alcanzar" es ≥ cuando más es mejor y ≤ cuando menos es mejor). Sin valor o sin meta: "sin meta". Verde es obligatorio; rojo y súper verde son opcionales (sin súper verde nunca se pinta súper verde). El valor rojo se guarda y se muestra como referencia (ver pendientes). Ejemplo: tickets firmados con solo verde 100 → 100 % es verde y 97 % es rojo.
5. **Metas con vigencia:** una meta aplica desde la fecha que se indica (hoy o después). El semáforo de un periodo usa la meta vigente en su último día (o hoy, si sigue abierto). Ejemplo: verde 8 desde el 1 de noviembre y verde 10 desde el miércoles 25 → la semana del 16 al 22 se pinta con 8 y la del 23 al 29 con 10. Una meta que todavía no empieza se puede quitar; una vigente se reemplaza con otra.
6. **Orden de la meta:** más es mejor → rojo < verde < súper verde; menos es mejor → rojo > verde > súper verde (solo entre los valores capturados).
   **Metas por ruta:** una meta es de toda la empresa o de una ruta. Cada ruta del desglose se pinta con su meta; sin meta propia usa la de la empresa solo en promedios y porcentajes (la meta de un conteo es de toda la empresa). La empresa usa su meta; sin ella, si todas las rutas activas tienen meta, la suma de las de ruta en conteos y montos (clientes nuevos 6 en F y 6 en K → 12) o su promedio en promedios y porcentajes. Ejemplo: facturación F verde 16,963, K 12,650 y empresa 29,613 a la semana: cada una con la suya.
7. **Meta y periodo.** La meta se escribe al día, a la semana o al mes:
   - Promedios y porcentajes: valen igual para cualquier periodo.
   - Conteos y montos que se suman (clientes nuevos, facturación, toques, fuera de tiempo, fuera de cobertura): se escalan por días; al mes cuenta 1 por mes completo (3 en un trimestre) y días / 30 en otro caso. Ejemplo: 20 clientes nuevos a la semana en un mes de 31 días → 88.57.
   - Invitados distintos (clientes atendidos): no se suman de una semana a otra, así que la meta solo se compara en periodos de su tipo (semanal con semanas, mensual con meses); en otro periodo la tarjeta dice por qué no tiene semáforo.
   - En el periodo abierto, los conteos se comparan con la parte transcurrida. Ejemplo: 35 clientes atendidos a la semana, el miércoles → 15.
   - El desglose por ruta usa la meta solo en promedios y porcentajes: la meta de un conteo es de toda la empresa.
8. **Avance contra la meta:** la barra va del menor al mayor de rojo, verde, súper verde y el valor, con un margen de 10 % de ese rango a cada lado; cuando menos es mejor se voltea para que el lado bueno quede siempre a la derecha. Debajo, cuánto falta para el siguiente color: "Faltan 1 para verde" (más es mejor) o "Hay que bajar 2 para verde" (menos es mejor); "Meta alcanzada" o "Súper verde alcanzado" cuando ya no hay siguiente. Ejemplo: rojo 8, verde 10, súper verde 11 y valor 9 → faltan 1 para verde.
   **Equivalencias de una meta:** en conteos y montos, el verde equivale al día, a la semana, al mes (30 días) y al trimestre (3 meses o 13 semanas). Ejemplo: clientes nuevos 6 a la semana → 0.86 al día, 25.71 al mes y 78 al trimestre.
9. **Vista por ruta:** con una ruta elegida, cada indicador muestra el valor de esa ruta, su meta (la propia, o la de la empresa en promedios y porcentajes), su semáforo, su avance y sus últimas 8 semanas; los contadores cuentan esa ruta.
10. **Cálculo guardado:** cada noche a la 1:00 se calculan y guardan la semana, el mes y el trimestre en curso y los anteriores. Un periodo que nadie ha calculado se calcula la primera vez que se ve; "Recalcular" (KPIs, Editar) lo hace al momento. Un periodo futuro no se guarda.
11. **Alerta en rojo:** cuando cierra una semana, un mes o un trimestre, el proceso de esa noche manda un correo al responsable de cada indicador que cerró en rojo: la meta de la empresa y la propia de cada ruta (una ruta que usa la de la empresa no avisa). Un solo correo por responsable con todos sus rojos de ese periodo; cada indicador avisa una sola vez por periodo, aunque el proceso corra otra vez o se recalcule. Si el proceso no corrió, se ponen al día los periodos que cerraron en los últimos 7 días. Un responsable inactivo no recibe; uno sin correo queda registrado sin envío. Ejemplo: clientes atendidos verde 50 a la semana, responsable Gina; la semana del 7 al 13 de diciembre cierra con 41 → el lunes 14 a la 1:00 le llega "KPI en rojo: Clientes atendidos (Semana del 7 al 13 dic 2026)" con 41 y meta verde 50.

## Panel del día

1. **Estado de cada ruta:** "sin salir" mientras ninguna parada empezó; "en ruta" con alguna en camino, en sitio o cerrada y otras por visitar; "de regreso" cuando todas están cerradas. Salida, regreso y comida no cuentan como visitas.
2. **Llegada a tiempo:** la hora real de "Llegué" está a ± `Parada.ToleranciaLlegadaMinutos` de la hora estimada del plan. El indicador es llegadas a tiempo / llegadas del día. Ejemplo: estimada 10:30, cuentan de 10:15 a 10:45.
3. **Atraso (solo hoy):** la siguiente parada por visitar tenía hora estimada hace más de `Parada.ToleranciaLlegadaMinutos`. Ejemplo: estimada 10:30, a las 10:46 la tarjeta avisa "Atraso de 16 min".
4. **Horas extra:** el regreso estimado pasa de `Ruta.RegresoMaximo` (o el de sábado).
5. **Sin GPS (solo hoy):** una ruta "en ruta" cuyo chofer no ha mandado ubicación en `Gps.SinSenalMinutos`, o nunca.
6. **Pendientes (siempre al día de hoy, sin importar el día en pantalla):** paradas de días pasados sin cerrar; pedidos en Listo sin fecha de entrega; pedidos con `Planta.DiasProceso` días o más en planta (contados desde que entraron a esa etapa). Cada contador es el tamaño de la lista que abre.
7. **Indicadores del día:** recolecciones y entregas realizadas contra planeadas, cobrado de referencia (lo que declaran los choferes), % de llegadas a tiempo y pedidos en planta ahora (en planta o listos).
8. **Carga de 7 días** desde hoy: paradas que ocupan cupo, con las fijas, contra el cupo de cada ruta (lo mismo que cuenta la agenda).

## GPS del chofer

1. Durante el turno, la app manda la ubicación del teléfono cada 30 a 60 segundos. Sin señal las guarda y las manda juntas al volver la conexión.
2. Solo se guarda si el chofer tiene ruta ese día. Se descartan las lecturas que no son del día de la ruta, las que tienen hora futura y las que tienen precisión peor que `Gps.ToleranciaMetros`.
3. **Mapa en vivo:** la lectura más reciente es la posición del chofer y se envía a oficina en ese momento (SignalR). Una lectura atrasada (por ejemplo, de cuando no había señal) no regresa el punto del mapa. Si pasan `Gps.SinSenalMinutos` sin una lectura nueva, el punto se queda donde estaba pero se ve gris ("sin señal desde las 11:00"), con cualquier estado de la ruta; el API manda con cada posición desde cuándo deja de ser actual (`signalLostAt`). Ejemplo: última lectura 11:00 con 10 minutos → gris desde las 11:10.
4. **Recorrido (historial reducido):** se guarda la primera lectura del día y después una cada `Gps.HistorialSegundos`, o antes si el chofer se movió `Gps.HistorialMetros` o más. Un reenvío no se guarda dos veces.

Ejemplo: con lecturas cada 30 s sin moverse, se guardan las de 10:02 y 10:04 después de la de 10:00. Si a las 10:01 ya avanzó 150 m, esa también se guarda.

5. **El invitado ve a su chofer** solo mientras su parada está "en camino": antes (aunque el chofer ya esté en ruta) y después de "Llegué" no ve su ubicación. Ve su foto (la que puso oficina en Usuarios o el chofer en su app; sin foto, un ícono), su nombre de pila, la placa de la unidad, la ruta, la última posición (gris pasados `Gps.SinSenalMinutos`) y la hora estimada de llegada: desde la hora de esa posición, la línea recta a su dirección por `Ruta.FactorDistancia` a `Ruta.VelocidadPromedio`, el mismo cálculo del plan de ruta mientras no se conecta Google. Ejemplo: a unos 3 km en línea recta, × 1.4 = 4.2 km a 18 km/h → 14 minutos después de la lectura.

## Comida del chofer

1. **Plan:** mientras el chofer no sale a comer, la ruta coloca la comida (`Comida.Minutos`) después de la primera parada que termina pasadas las `Comida.Desde`, nunca entre los pasos de un viaje.
2. **Salir a comer:** desde la app, una vez al día, con el turno abierto y sin una parada en camino o en sitio.
3. **Recálculo:** desde que sale a comer, la comida va después de la última parada cerrada antes de salir (o antes de la primera si no había cerrado ninguna), y las paradas pendientes se calculan desde el regreso: la hora real de "Regresé de comer" o, mientras sigue comiendo, la salida más `Comida.Minutos`. Ninguna parada se adelanta a lo que ya tenía calculado. Ejemplo: sale a comer a las 13:10 con 60 minutos y no ha regresado → regreso estimado a las 14:10; la siguiente parada, a 24 minutos, queda a las 14:34. Lo ven la app, Rutas, el Panel del día y la vista del chofer.
4. **Olvidos:** si sale "en camino" a una parada o cierra el turno sin marcar el regreso, la comida termina en ese momento. El regreso nunca queda antes de la salida.
5. La foto opcional del tablero que se tomaba al iniciar y al cerrar el turno la reemplazó el [checklist del turno](#checklist-del-turno). Las fotos que ya se habían tomado siguen en los documentos de la unidad.

## Flota

| Evento | Avisa |
| --- | --- |
| Verificación | Al iniciar su periodo según la placa, 15 días antes de que cierre y al vencer |
| Seguro | 30 y 7 días antes, y el día que vence |
| Pagos recurrentes | 15 y 3 días antes de cada fecha |
| Tarjeta de circulación | 30 días antes |
| Servicio | Por kilometraje o fecha, lo que llegue primero |
| Falla reportada por un chofer | Al momento |

- Avisos por correo y notificación; el aviso se repite hasta que se registra el pago o la renovación con comprobante.
- Resumen semanal por correo de lo que vence en 30 días.
- El kilometraje de la unidad se actualiza con el inicial y final de cada turno.

Cómo se calcula (semana 5, en el API):

1. **Días de aviso editables.** Los días de cada evento, sus destinatarios y canales están en las reglas de aviso (`GET|PUT /avisos-flota/reglas`). Valores iniciales: verificación 15 y 0, seguro 30, 7 y 0, pagos 15 y 3, tarjeta 30, servicio 15 y 0, falla 0.
2. **Verificación por placa (calendario de la CDMX).** Una unidad marcada "exenta de verificación" (las trimotos) no tiene calendario ni aviso. Para las demás cuenta el último dígito de la placa: 5 y 6 verifican en enero-febrero y julio-agosto; 7 y 8 en febrero-marzo y agosto-septiembre; 3 y 4 en marzo-abril y septiembre-octubre; 1 y 2 en abril-mayo y octubre-noviembre; 9 y 0 en mayo-junio y noviembre-diciembre. Si no hay verificación registrada desde que empezó el periodo vigente, "toca verificar" hasta que cierra y después queda vencida. Ejemplo: placa que termina en 4, última verificación en marzo; el 20 de noviembre está vencida porque el periodo de septiembre-octubre cerró sin verificar.
3. **Seguro y tarjeta de circulación** por su fecha de vigencia. Ejemplo: seguro que vence el 20 de diciembre avisa el 20 de noviembre (30 días), el 13 de diciembre (7) y el 20 de diciembre.
4. **Servicio por km o fecha, lo que llegue primero.** El siguiente servicio es el último más `ServicioCadaKm` y más `ServicioCadaMeses` (de la unidad o de la configuración). Ejemplo: servicio el 1 de mayo a 20,000 km, cada 10,000 km o 6 meses → toca el 1 de noviembre o a los 30,000 km. Una unidad sin servicio registrado se marca.
5. **Pagos recurrentes** por su próxima fecha. Registrar el pago en la bitácora mueve la fecha según su periodicidad (mensual, bimestral, trimestral, semestral o anual) y suma al gasto del año.
6. **Recordatorio:** pasada la fecha, el aviso se repite cada 7 días hasta que se registra algo. El servicio vencido por kilometraje (sin fecha) se recuerda los lunes.
7. **Gasto del año y costo por km:** suma de los montos de la bitácora del año, entre los kilómetros recorridos en el año (del primer kilometraje registrado del año al actual).
8. **Asignar una unidad a una ruta** fuera de servicio, con falla abierta o con seguro, tarjeta o verificación vencidos pide confirmar. Una unidad no puede estar en dos rutas el mismo día.
9. **Aviso en la campana (hecho, proceso "Avisos de flota"):** cada noche a las 00:30 (y al arrancar el API) se revisa cada unidad activa. Cada fecha que avisa hoy según los puntos 2 a 6 manda un aviso a la campana del menú, solo si su regla tiene el canal Web. El aviso lleva la placa y el mensaje de la tarjeta. Ejemplos: "Seguro vence el lun 14 dic (en 7 días)." o "Tenencia: pago el vie 11 dic (en 3 días).". Lo ven quienes ven Unidades, Rutas o Panel del día, y cualquiera lo marca como atendido para todos.
   - Correr el proceso otra vez el mismo día no repite avisos.
   - Una fecha sin registro (sin seguro capturado, sin servicio) se ve en la tarjeta pero no avisa, porque no tiene día de aviso.
   - Ejemplo: seguro que vence el 20 de diciembre, con regla "30,7,0" y canal Web → avisos el 20 de noviembre, el 13 y el 20 de diciembre. Si pasa la fecha sin registrar la renovación, se repite el 27 de diciembre, el 3 de enero, y así cada 7 días.
   - Destinatarios de la regla: la campana no se filtra por ellos (la ve quien tiene las pantallas de flota); sirven para el correo (punto 10).
10. **Aviso por correo (hecho, mismo proceso):** las fechas que avisan hoy de las reglas con el canal Correo se mandan por correo a sus destinatarios. Cada destinatario recibe **un solo correo** con todos sus avisos del día, agrupados por unidad (placa, marca y modelo, y el mensaje de la tarjeta), con un botón a Unidades.
   - Destinatarios ("Correos o roles", separados por coma o punto y coma): un correo se usa tal cual; un rol, por su clave (`Administracion`) o su nombre (`Administración`), manda a sus usuarios activos que tengan correo. Un usuario sin correo no recibe nada.
   - Correr el proceso otra vez el mismo día solo manda lo que no se había mandado (se guarda cada aviso enviado, tabla `fleet_email_notices`, antes de mandarlo). Si el servidor de correo falla, queda anotado y no se reintenta ese día.
   - Ejemplo: seguro de NY2222B que vence en 7 días y servicio de A12BCD hoy, reglas con canal Correo y destinatario `Administracion` → cada usuario de Administración con correo recibe a las 00:30 "Avisos de flota: 2 avisos para hoy (jue 17 dic)".
   - El resumen semanal está en el punto 12.
11. **Falla por correo (hecho):** cuando un chofer reporta una falla desde su app, además de la campana sale al momento un correo a los destinatarios de la regla Falla, si tiene el canal Correo. Dice quién la reportó, la gravedad, la unidad y la ruta, la descripción, el día y la hora del reporte, y si trae foto (la foto se ve en la bitácora de la unidad); el botón "Ver la unidad" abre su ficha. Una falla que la app manda otra vez desde su cola sin señal no repite el correo. Ejemplo: "Falla alta en la unidad NY2222B (Ruta K)".
12. **Resumen semanal por correo (hecho, proceso "Resumen de flota"):** el día `Flota.ResumenDia` (lunes) a partir de `Flota.ResumenHora` (7:00), cada destinatario de las reglas con canal Correo recibe un correo con lo que ya venció o vence en los próximos `Flota.ResumenDias` (30) días de los eventos de sus reglas, agrupado por unidad y con lo vencido primero: verificación, seguro, tarjeta, pagos, servicio, fallas abiertas y unidades fuera de servicio. Lo que nunca se registró (sin seguro, sin servicio) no sale.
   - El proceso revisa cada 15 minutos si ya toca; sale una vez ese día por destinatario (tabla `fleet_summary_emails`). Si el API estuvo apagado a esa hora, sale en cuanto vuelve ese mismo día; otro día, hasta la siguiente semana.
   - Quien no tiene nada pendiente no recibe correo.
   - Ejemplo: lunes 7:00, seguro de A12BCD vencido el 14 de diciembre y servicio el 4 de enero → "Resumen semanal de flota (lun 21 dic): 1 vencido o con falla y 1 por vencer".

## Usuario y contraseña por correo

Cuando oficina da de alta un usuario o le asigna una contraseña temporal, el usuario la recibe por correo. Es la forma de entrar a la web de oficina; no hay verificación en dos pasos.

1. **Alta (hecho):** al crear un usuario con correo, le llega "Tu usuario de CleanCom" con su usuario, la contraseña inicial y el botón "Entrar a CleanCom" (la dirección sale de `Web__Url`). Al entrar se le pide cambiarla y la inicial deja de servir.
2. **Contraseña temporal (hecho):** Usuarios › Restablecer contraseña le manda "Tu contraseña temporal de CleanCom" con su usuario y la nueva contraseña. Se cierran sus sesiones abiertas y la cambia al entrar.
3. **Chofer:** el correo le dice que entre en la app CleanCom Chofer, sin botón a la web. Si la olvida, pide a oficina una nueva.
4. **Aviso a oficina:** después de guardar, la pantalla dice qué pasó. El usuario se crea o la contraseña se cambia aunque el correo falle.
   - "Le enviamos su usuario y contraseña a ana@cleancom.mx."
   - "No tiene correo: compártele su usuario y contraseña."
   - "No se pudo enviar el correo a ana@cleancom.mx (motivo): compártele su usuario y contraseña."
5. **Olvido:** quien tiene correo usa "¿Olvidaste tu contraseña?" (ver la sección siguiente). La contraseña nunca se vuelve a mostrar en el sistema.

## Restablecer contraseña de oficina

"¿Olvidaste tu contraseña?" en el inicio de sesión de la web de oficina. El invitado no usa contraseña (entra con código y PIN).

1. **Pedir la liga:** escribe su usuario o su correo. Si es un usuario activo de oficina con correo registrado, le llega un correo con una liga a `/restablecer-contrasena`. Si el correo lo tienen varios usuarios, a cada uno le llega su propia liga con su usuario.
2. **Misma respuesta siempre:** exista o no el usuario, tenga o no correo, la pantalla dice lo mismo ("Si tiene un correo registrado, te mandamos una liga"), para que nadie sepa qué usuarios existen. Quien no tiene correo (por ejemplo, un chofer) pide a Administración una contraseña temporal.
3. **Vigencia y uso único:** la liga vale `Acceso.RestablecerMinutos` (60) y sirve una vez. Pedir otra deja sin efecto las anteriores. Ejemplo: pedida a las 12:00 → a las 12:59 sirve, a las 13:00 ya no.
4. **Límite:** hasta `Acceso.RestablecerPorHora` (3) ligas por usuario en una hora; las demás no se mandan (con la misma respuesta). Pedir y usar la liga también tienen un límite de 5 por minuto por IP.
5. **Contraseña nueva:** mínimo 8 caracteres. No se pide cambiarla al entrar (la eligió el usuario), desbloquea la cuenta si estaba bloqueada por intentos fallidos y cierra todas sus sesiones abiertas.
6. **Seguridad:** del token solo se guarda su hash (tabla `password_resets`). La dirección de la web sale de la configuración del servidor (`Web__Url`), nunca de la petición.

## Bitácora de cambios

Quién cambió qué y cuándo en los registros clave, para revisar errores y responder "¿quién movió esto?".

1. **Qué se registra:** invitados y sus direcciones, pedidos, rutas y sus zonas, metas de KPI, usuarios (y el cambio de su rol) y permisos de roles. La configuración de Operación ya guarda cada cambio como una fila nueva con quién y desde cuándo, así que no entra aquí.
2. **Cada entrada:** acción (alta, cambio, baja o reactivación), quién (o "Sistema" si fue un proceso automático), cuándo y cada campo con su valor anterior y nuevo. En un alta van los valores con que se creó.
3. **Baja y reactivación:** apagar "activo" es una baja y prenderlo una reactivación, aunque cambien otros campos a la vez. Quitar un permiso o el rol de un usuario también es una baja.
4. **Solo lo que cambió de verdad:** un campo que se guarda con el mismo valor no se registra, ni los campos técnicos (quién y cuándo modificó, último acceso, datos de seguridad del usuario). Si solo cambiaron esos, no hay entrada. Ejemplo: oficina cambia la colonia de "Portales" a "Portales Norte" y vuelve a guardar la calle igual → una entrada "Cambio" con Colonia: Portales → Portales Norte.
5. **Permisos:** guardar los permisos de un rol registra solo los que cambiaron de nivel, se agregaron o se quitaron.
6. **Lectura:** en la ficha del CRM, pestaña Bitácora (el invitado y sus direcciones; pide ver Clientes (CRM)). La bitácora general (Usuarios › Bitácora) es solo para SuperUser y Administración y filtra por tipo de registro, número y fechas; un registro trae también lo que le pertenece (una ruta con sus zonas, un usuario con su rol).
7. **No se edita ni se borra.** Los textos largos se guardan hasta 300 caracteres. Los cambios masivos hechos directo en la base (por ejemplo, cerrar sesiones al bloquear la app) no pasan por la bitácora.
