# Agendar

**Ruta actual:** `/logistica/agendar` · **Rol:** Administración

Captura de una recolección por teléfono o WhatsApp. La fecha la calcula el motor de agenda del API, el mismo que usa la app del invitado.

## Se conserva

- Buscar invitado por nombre o teléfono; si existe se precargan sus datos y los cambios actualizan su ficha ("Capturar otro cliente").
- Campos: nombre, WhatsApp, tipo (cliente final, convenio o empresa), calle y número, CP, colonia, cómo nos conoció (lista del catálogo), campaña, preferencias de aviso (push, WhatsApp de servicio, WhatsApp de promociones), link de Maps, referencias, cuándo prefiere (cualquier hora, mañana, tarde, hora específica), prendas aproximadas, hora de registro editable, notas para el chofer, prioridad.
- Panel "Así se agenda": zona y colonia, fecha calculada, explicación paso a paso (días de la zona, corte, primer día con cupo y lugar "9 de 14") y otros días de la zona con su ocupación.
- "Agendar y avisar al cliente".

## Mejora

- Dirección con autocompletado de Google: se obtienen colonia, CP y coordenadas exactas; el link de Maps ya no es necesario.
- Zona por coordenadas en lugar de por CP.
- Cambiar de día con un clic en los otros días de la zona.
- Elegir dirección entre las guardadas del invitado.
- Aviso automático por push o WhatsApp según el invitado; ya no se abre WhatsApp Web.
- Línea de servicio en la captura (tintorería, lavandería, planchaduría, sastrería, calzado).
- Aplicar un beneficio vigente del invitado (hecho): "Aplicar beneficio" lista sus sellos y cupones disponibles; el API revisa línea, vigencia y si se combinan, y los aparta para el pedido.

## Endpoints

- `GET /invitados/buscar?q=` (nombre o teléfono en cualquier formato), `GET /invitados/{id}`.
- `POST /invitados` (con su primera dirección), `PUT /invitados/{id}`, `POST /invitados/{id}/direcciones`, `PUT /invitados/{id}/direcciones/{addressId}`. Al guardar una dirección se le asigna su zona (polígono, código postal o la elegida a mano). Un WhatsApp repetido responde 409 con el nombre del invitado que ya lo tiene.
- `POST /agenda/disponibilidad` → zona y cómo se encontró, ruta, fecha mínima, fecha, lugar, otros días con ocupación y explicación. Acepta una dirección guardada o la que se está capturando (coordenadas o CP), y una zona elegida a mano.
- `POST /agenda/agendar` → pedido creado en Agendado con su parada de recolección, o `scheduled: false` con la siguiente fecha si el día se llenó mientras se capturaba. Con `date` se agenda en otro día de la lista.
- `GET /agenda/tablero?from=&days=` → agenda al pie de la pantalla: por día y ruta, ocupación contra el cupo (calculada en el API), días inhábiles y recolecciones. Sin fecha, la semana actual; de 1 a 31 días.
- `GET /pedidos` → recolecciones de hoy en adelante o de un invitado (para confirmar cuántas se van al eliminarlo).
- `DELETE /pedidos/{id}` y `DELETE /invitados/{id}` → **solo SuperUser y Administración**, fijo en el código (Roles y permisos no lo puede dar a otro rol). Son baja lógica: nada se borra; el pedido y su parada quedan inactivos y su lugar en la agenda se libera. Dar de baja a un invitado da de baja también sus direcciones y pedidos.

## Pantalla (semana 2)

- Buscar invitado o capturarlo con su primera dirección. Sin la ubicación, la zona sale del código postal.
- Colonia: se elige de una lista con las colonias del catálogo oficial para ese código postal (si solo hay una, se elige sola) y llena la alcaldía. Cambiar el código postal vacía la colonia y la alcaldía. Si el código postal no está en el catálogo, la colonia se escribe a mano.
- Ubicación con mapa (OpenStreetMap mientras no estén las llaves de Google): con la calle y el código postal capturados, `GET /direcciones/ubicar` coloca el pin solo y dice qué tan preciso fue (dirección, calle, colonia o código postal). La oficina arrastra el pin o hace clic en el mapa donde está la casa. Un pin colocado a mano, o la ubicación que ya tenía la dirección, no se sobrescribe al seguir escribiendo; "Ubicar con la dirección" lo vuelve a buscar. Las coordenadas se pueden seguir pegando como "latitud, longitud".
- **Editar dirección:** cada dirección guardada tiene "Editar" (aquí y en la ficha del CRM; pide editar Agendar), con el mismo formulario y mapa, ya lleno. Al guardar, el API vuelve a ubicar la zona; una zona puesta a mano se conserva y se cambia con "Cambiar".
- Elegir la dirección; si está fuera de cobertura, elegir la zona a mano ahí mismo. Con "Cambiar" se elige otra zona o se regresa a "Automática (por cobertura)" (polígono o Operación › Cobertura). Pide editar Agendar.
- Panel "Así se agenda" con la fecha, el lugar, la explicación y los otros días de la zona para cambiar con un clic.
- **Prendas (opcional):** al marcar una línea de servicio aparecen sus prendas de la lista de [Precios](precios.md), plegadas, con − y +. Cada prenda marca su línea, "Prendas aproximadas" vacía toma las piezas elegidas y se ve el **estimado**. Se guardan con el pedido. Desde Responder rápido, "Agendar" llega con las prendas de la cotización (`/agendar?prendas=12:2,15:3.5`). Reglas en [Prendas del pedido](../../03-reglas-de-negocio.md#prendas-del-pedido).
- Botón "Agendar el …".
- Al elegir o capturar al invitado se abre una ventana con sus direcciones y el panel "Así se agenda". "Cerrar sin agendar" (o Esc) la cierra sin crear nada; al agendar se cierra sola y avisa la fecha. Si el motor no pudo agendar, la ventana sigue abierta con el motivo.
- Agenda con ‹ Hoy ›, selector de fecha y vista **Semana** (7 días con la ocupación de cada ruta, por ejemplo "K 14/14 lleno", y sus tarjetas) o **Día** (una columna por ruta y filas por turno: mañana, tarde, hora específica y cualquier hora). Las tarjetas llevan el color de la ruta; al abrirlas se ve el detalle y, solo para SuperUser y Administración, Eliminar. Cuando existan horas estimadas (semana 3) la vista Día puede pasar a un eje de horas.

## Criterios de aceptación

- Mismo resultado que la app del invitado para la misma dirección y hora.
- Registro a las 18:51 en zona K3 → no entra el mismo día.
- Dos personas no pueden tomar el último lugar del mismo día y ruta.
