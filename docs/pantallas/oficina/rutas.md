# Rutas

**Ruta actual:** `/logistica/rutas` · **Rol:** Administración

Planeación del día por ruta: chofer, unidad y paradas en orden, con horas estimadas y mapa.

## Se conserva

- Por ruta: chofer, unidad, paradas, km y hora de regreso.
- Salida de Leones (carga de la unidad, 09:00) y entrega de ruta en Leones (descarga) como inicio y fin.
- Por parada: número de orden, nombre, dirección, hora estimada, tipo (recolección, entrega, entrega y recolección), convenio, turno (mañana, tarde), paso de viaje, restricciones ("Antes: a las 2:00 p.m.", "Dentro del estacionamiento"), y aviso "Fuera de su turno".
- Comida del chofer de 1 hora.
- Botones ▲ ▼, Mapa y Cambiar por parada; mapa con los números del orden de visita.
- Agregar paradas fijas del día, agregar viaje entre tiendas o desde bodega ("Viaje de un día") y agregar parada de insumos o traspaso ("Parada de un día").
- "Viaje de un día": ruta, tipo, turno, lugar en la ruta, qué se lleva y pasos (lugar del catálogo, qué se hace, nota), con "+ Otro paso" y "+ Regresar al inicio".
- "Parada de un día": ruta, tipo (convenio, insumos, traspaso), turno, lugar en la ruta, qué es, insumos o carga y dirección.
- Recálculo del orden con cada cambio y, en ruta, desde donde va el chofer.

## Mejora

- Optimización con el motor de rutas (primera versión: tiempos por calle de GraphHopper y optimizador propio; Google Route Optimization si se solicita) respetando ventanas, pasos en orden, comida, inicio y fin en la base y posiciones fijas.
- Bloqueo o aviso antes de guardar: horas extra (hoy la Ruta F regresa a las 19:36) y paradas fuera de ventana (hoy Wildress Roma queda a las 18:24 con límite a las 4:00 p.m.).
- Tablero de planeación: columna por ruta más paradas sin asignar; arrastrar entre rutas y ver el efecto en horas y km al momento.
- Vista de línea de tiempo por ruta con las ventanas.
- Fijar posición: una parada movida a mano queda fija.
- Trazo por calles reales con Routes API.
- Un solo botón "Agregar" con selector de tipo; lugares del catálogo y direcciones con autocompletado de Google, sin pegar links.
- Aviso de capacidad cuando las prendas estimadas pasan las 140 de la unidad.
- Aprobar o rechazar solicitudes de cambio de orden que mande el chofer.

## Cómo quedó (semana 3, sin Google)

- **Plan por ruta y día** (`GET /rutas/dia?fecha=`): chofer (el asignado ese día o el operador cuya ruta habitual es), paradas en orden con hora estimada, espera, km desde la anterior y ventana; salida de la base (`Ruta.SalidaBase`), comida del chofer (`Comida.Desde` y `Comida.Minutos`) y entrega de ruta en la base. La base es el lugar de tipo Base (hoy Leones) y su nombre llega en `baseName`.
- **Estimación:** los traslados salen del motor de rutas configurado (`Routing:TravelTimes`; hoy `LineaRecta`: distancia en línea recta × `Ruta.FactorDistancia` a `Ruta.VelocidadPromedio` km/h); minutos por parada de Operación (recolección 15, entrega 10, entrega y recolección 25, traslado 12). La nota bajo el título dice de dónde salen. El orden de Optimizar sale del optimizador configurado (`Routing:Optimizer`; hoy `Propio`, con el costo de `docs/03-reglas-de-negocio.md` y `Ruta.PesoRetraso` y `Ruta.PesoHolgura` de Operación). Cambiar a OSRM/VROOM o a Google no toca la pantalla. Si el motor falla, la ruta muestra la alerta del respaldo.
- **Mapa:** las líneas unen las paradas en línea recta en el orden de visita; no siguen las calles.
- **Ventanas:** mañana y tarde según `Turno.Manana` y `Turno.Tarde`; cualquier hora = toda la jornada; hora específica ± `Parada.VentanaHoraEspecifica`; "Antes de" la cierra antes.
- **Optimizar** (`POST /rutas/dia/{id}/optimizar`), orden propio mientras llega Google: las iniciadas primero, luego las fijadas como primera, las demás por la siguiente más cercana dando prioridad a la ventana que cierra antes, y las fijadas como última. Los pasos de un viaje respetan su orden. Una parada movida a mano conserva su posición.
- **▲ ▼ y Fijar** (`PATCH /paradas/{id}`): mover una parada la deja fija; un paso de viaje no puede quedar antes de su paso anterior.
- **Alertas:** horas extra (regreso después de `Ruta.RegresoMaximo`, o del de sábado), parada fuera de su ventana, prendas sobre `Unidad.CapacidadPrendas`, más paradas que el cupo, sin chofer, sin coordenadas y paradas nuevas sin acomodar.
- **Chofer del día** (`PUT /rutas/{rutaId}/dias/{fecha}/chofer`): vacío regresa al habitual; un operador no puede tener dos rutas el mismo día. La app del chofer ve exactamente el mismo orden.
- **Agregar** (un solo botón con selector): **parada de un día** (`POST /paradas`, un lugar) o **viaje de un día** (`POST /viajes`, dos o más pasos en orden, con "+ Otro paso" y "+ Regresar al inicio"). Se capturan igual que las paradas fijas: tipo, qué se hace, turno, lugar en la ruta, insumos o qué se lleva y, por paso, lugar o dirección con link de Maps, qué se hace, turno, "antes de", indicación y nota. Ocupan cupo; pasarse del cupo sale en las alertas. No se agregan a días pasados ni inhábiles.
- **Quitar** (`DELETE /paradas/{id}`, baja lógica): quita la parada ese día; un paso quita todo su viaje. No aplica a la recolección de un pedido (se elimina desde la agenda) ni a lo que el chofer ya inició. Una parada fija quitada un día no regresa con la generación nocturna; "Agregar las fijas del día" la repone.
- **Recargar no optimiza:** el orden se guarda en cada parada y se lee de la base; al abrir o recargar solo se recalculan horas, km y regreso con ese orden. Las paradas nuevas sin posición van después de las ya ordenadas.
- **Optimización automática** ([regla 5](../../03-reglas-de-negocio.md#rutas-y-optimización); interruptores `Ruta.OptimizacionAutomatica`, `Ruta.OptimizacionDiaria` y `Ruta.SugerenciaPorRetraso` en Operación › Reglas): antes de que el chofer inicie el turno, agregar, quitar o mover una parada en esta pantalla reacomoda la ruta al momento (las movidas a mano quedan fijas); lo que llega de la agenda, la app del invitado o las paradas fijas se acomoda en la siguiente corrida del proceso "Optimizar rutas" (cada 2 minutos). A las 7:00 (`Ruta.OptimizacionHora`) se optimizan las rutas del día y la campana avisa por ruta ("Ruta optimizada" o "Ruta por revisar", con "Ver en Rutas").
- **Orden sugerido** (con el turno iniciado): un recuadro arriba de la ruta con el motivo, lo que mejora y el orden propuesto de lo que falta (con el lugar que hoy tiene cada parada). Quien edita Rutas presiona **Aplicar orden sugerido** (`POST /rutas/dia/{id}/orden-sugerido`) o **Conservar el orden actual** (`DELETE /rutas/dia/{id}/orden-sugerido`); los demás solo lo ven. Si después llega otra parada, la sugerencia deja de mostrarse y el proceso calcula otra. También llega a la campana como "Orden sugerido" y se marca atendido al aplicarla o descartarla.
- **En vivo** (hub `operacion`, evento `rutas`): cuando cualquiera guarda un cambio en una ruta del día que se está viendo (otro usuario que mueve, fija, agrega, quita u optimiza; la agenda; el chofer desde su app; un proceso nocturno), la pantalla se recarga sola en menos de un segundo, para que nadie trabaje sobre un orden viejo. Junto a la fecha se ve "En vivo", "Reconectando…" o "Sin conexión en vivo". Un cambio que no cambia nada (por ejemplo Optimizar cuando el orden ya era el mejor) no avisa. Lo guardado con cargas masivas se ve al recargar.
- **Acomodo:** las rutas van lado a lado en pantallas anchas (F a la izquierda, K a la derecha, en orden de código) y una debajo de otra en pantallas angostas; el mapa del día va abajo de ambas.
- **Mapa del día** (OpenStreetMap mientras no estén las llaves de Google): la base (B, el lugar de tipo Base de Operación › Tiendas y bodegas, que `GET /rutas/dia` manda en `baseName`, `baseLat` y `baseLng`) y las paradas de cada ruta con su número de orden y el color de la ruta, unidas en ese orden desde la base y de regreso, en línea recta. Al pasar el mouse sobre una parada se ve el nombre, la dirección, la hora estimada y la ventana; las cerradas se ven más claras. Botones por ruta para mostrarla u ocultarla; avisa cuántas paradas no tienen ubicación. Se actualiza al reordenar u optimizar.
- **Pendiente en esta pantalla:** trazo por calles (con Google), tablero para arrastrar entre rutas, simular, unidad y solicitudes de cambio del chofer.

## Endpoints

- `GET /rutas/dia?fecha=`, `PUT /rutas/{rutaId}/dias/{fecha}/chofer` (la unidad llega en la semana 5).
- `POST /rutas/dia/{id}/optimizar`, `POST /rutas/dia/{id}/simular` (efecto de un cambio sin guardar).
- `PATCH /paradas/{id}` (posición, fijar), `POST /paradas` (parada de un día), `POST /viajes` (viaje de un día), `DELETE /paradas/{id}` (quitar, baja lógica). Pendiente: ventana editable en la ruta.
- `POST /paradas-fijas/generar?fecha=`.

## Criterios de aceptación

- Un viaje de 3 pasos siempre queda en orden tras optimizar (seguido cuando sus horas lo piden, como el Traspaso K).
- Una parada fijada no cambia de posición al recalcular.
- Guardar una ruta con regreso posterior a 18:00 muestra la alerta de horas extra.
- Si un usuario reordena una ruta, otro que tiene Rutas abierta en ese día ve el orden nuevo sin recargar.
