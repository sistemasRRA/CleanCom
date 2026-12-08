# Clientes (CRM) y ficha del invitado

**Rutas actuales:** `/logistica/clientes`, `/logistica/clientes/{id}` · **Rol:** Administración

Clasifica a cada invitado por su frecuencia real y arma la lista de a quién llamar un día antes de que la ruta pase por su zona.

## Lista: se conserva

- Indicadores por estatus: Le toca, En riesgo, Nuevo, Activo, Inactivo, Prospecto (hoy 26, 76, 18, 31, 264 y 240 de 655).
- "Llamar hoy" y "Todos"; búsqueda por nombre, colonia o teléfono; filtro por ruta; "Nuevo cliente" (ventana en la misma pantalla, con el mismo formulario de Agendar: datos, primera dirección, colonia del catálogo y mapa; al guardar se abre su ficha, desde donde se puede agendar. Pide el permiso de editar Agendar, como `POST /invitados`).
- Columnas: invitado con teléfono y colonia, zona, estatus, por qué ("Pide cada 7 días; su último servicio fue hace 9"), visita sugerida; acciones WhatsApp, Ficha y Agendar.

## Lista: mejora

- Registrar el resultado de la llamada desde la misma lista, sin abrir la ficha; el invitado sale de "Llamar hoy" hasta su fecha de volver a contactar.
- **Reactivación (semana 7, hecho):** los perdidos que se mandan desde Clientes y fuentes aparecen en "Llamar hoy" con la etiqueta "Reactivación", sin importar su estatus ni su zona, hasta que se registra un contacto (`reactivation` en la fila).
- Estatus calculado cada noche en el API con umbrales configurables.
- Reactivación automática: push o WhatsApp de marketing a Le toca y En riesgo (con aceptación previa).
- Filtro por tipo (cliente final, empresa, tienda interna) y por estado de cuenta de app.

## Ficha: se conserva

- Indicadores: estatus, servicios, frecuencia, le toca.
- Datos: nombre, WhatsApp, otro teléfono, calle y número, CP, colonia, link de Maps, referencias, correo, tipo, cómo nos conoció, info de ruteo, observaciones, recibe avisos por WhatsApp, cliente activo.
- Registrar contacto: canal, resultado, nota, volver a contactar el (con cálculo automático si se deja vacío).
- Seguimiento: estatus automático o manual, frecuencia fija, próximo contacto, etiquetas.
- Historia: pedidos, visitas, WhatsApp y llamadas.
- "Agendar recolección".

## Ficha: mejora

- Pestañas: Resumen, Datos, Direcciones, Pedidos, Contactos, Beneficios y, para empresas, Facturación y Contactos de la empresa.
- **Beneficios (hecho, semana 6):** sus sellos y cupones con estado, código y vencimiento; "Marcar como usado" y "Dar un sello o cupón" a mano (pide editar Promociones, Clientes o Pedidos; ver las promociones pide ver Promociones).
- Varias direcciones por invitado, cada una con su zona.
- Alerta "sin zona" o "sin ubicación en el mapa". En las direcciones de la ficha se elige o cambia la zona a mano, o se regresa a automática, igual que en Agendar, y "Editar" abre la dirección con su mapa para corregir datos o ubicación (pide editar Agendar).
- Un esquema de guardado por sección con bitácora de quién cambió qué.
- Historia legible y filtrable, con montos.
- Indicadores de valor: gasto total, ticket promedio, último servicio.
- Preferencias de aviso por canal: push, WhatsApp de servicio, WhatsApp de promociones.
- Detección y fusión de duplicados por teléfono.
- Tipo "Tienda / uso interno" para que las tiendas no cuenten en métricas.
- Estado de la cuenta de app (sin app, invitado, activa, bloqueada), último acceso, "Invitar a la app" y bloquear acceso.

## Endpoints

- `GET /invitados?estatus=&ruta=&q=`, `GET /invitados/llamar-hoy` (semana 2, hecho): filas con estatus, por qué, frecuencia, le toca, visita sugerida, próxima recolección y próximo contacto, más los conteos por estatus (sin tiendas) y cuántos hay en "Llamar hoy". Paginado: `pagina` (desde 1) y `porPagina` (50 por omisión, máximo 200); responde `rowCount` (filas con los filtros, en todas las páginas), `page` y `pageSize`. Los conteos no dependen de la página. La pantalla pide 25 por página y vuelve a la 1 al cambiar de pestaña, filtro o búsqueda. Permiso Clientes (CRM): View.
- `GET /invitados` también filtra por `tipo` (ClienteFinal, Convenio, Empresa, TiendaInterna) y `cuenta` (SinApp, Invitado, Activa, Bloqueada); cada fila trae `account` (semana 7, hecho).
- `GET /invitados/{id}/ficha` (hecho): datos, direcciones, evaluación del CRM, pedidos y contactos, más `value` (gasto total, tickets, ticket promedio, servicios, primero y último) y `account` (estado de la cuenta de la app, último acceso, fecha de invitación).
- `GET /invitados/{id}`, `PUT /invitados/{id}`, `POST /invitados`.
- `POST /invitados/{id}/contactos`, `PUT /invitados/{id}/seguimiento` (hecho; Clientes (CRM): Edit). Seguimiento: estatus manual, frecuencia fija, próximo contacto y no contactar.
- `GET /invitados/{id}/historia` (View, hecho): pedidos, visitas (con motivo o cobro de referencia), tickets, avisos (WhatsApp y push) y contactos en una lista, lo más nuevo primero, con montos. La pantalla filtra por tipo.
- `GET /invitados/telefono?whatsapp=&otro=&excluir=` (Agendar: View, hecho): al capturar o editar, invitados activos que ya tienen alguno de esos teléfonos; `blocksSave` si es el mismo WhatsApp. El formulario avisa mientras se escribe y, al capturar uno nuevo, ofrece "Usar este invitado" (en Agendar lo elige, en el CRM abre su ficha).
- `GET /invitados/{id}/duplicados` (View, hecho): otros invitados activos con el mismo teléfono.
- `POST /invitados/{id}/fusionar` `{ duplicadoId }` (solo SuperUser y Administración, hecho): fusiona el duplicado en este invitado y responde la ficha. Ver [Duplicados y cuenta de la app](../../03-reglas-de-negocio.md#duplicados-y-cuenta-de-la-app).
- `POST /invitados/{id}/invitar-app` (Edit, hecho): texto y link de WhatsApp de la invitación; guarda la fecha.
- `POST /invitados/{id}/bloquear-app` `{ blocked }` (Edit, hecho): bloquea o regresa el acceso a la app y responde la ficha.
- `GET /invitados/{id}/bitacora?pagina=&porPagina=` (View, hecho): bitácora del invitado y sus direcciones, lo más nuevo primero; pestaña Bitácora de la ficha. Ver [Bitácora de cambios](../../03-reglas-de-negocio.md#bitácora-de-cambios).

## Criterios de aceptación

- Un contacto "no contestó" sin fecha programa el siguiente para mañana y saca al invitado de "Llamar hoy".
- Capturar un teléfono existente avisa del duplicado.

## Estado (semana 2)

- El estatus se guarda con su "por qué" (`crm_snapshots`): lo calcula cada noche el proceso de Hangfire de las 00:05 con la regla `CrmRules`, y al consultar se recalcula solo lo que cambió (ver Usuarios › Procesos).
- Un servicio es un pedido activo, no cancelado, con fecha de recolección de hoy o antes. Mientras no se migre el historial del sistema actual, casi todos los invitados salen como Prospecto.
- La zona del CRM es la de la primera dirección activa con zona.

## Estado (semana 7)

- Lista: en "Todos" se filtra por tipo de invitado y estado de la cuenta de la app; las filas marcan el tipo (si no es cliente final) y la cuenta (si tiene).
- Preferencias de aviso por canal (push, WhatsApp de servicio, WhatsApp de promociones): se capturan y editan en el formulario del invitado y la ficha las muestra junto a la cuenta de la app. `InvitadoDto` trae `receivesPush` y `receivesPromotions`; en `POST|PUT /invitados` son opcionales y, si no se mandan, se conserva lo que tenía.
- Ficha por pestañas: **Resumen** (indicadores, por qué, duplicados, cuenta de la app, seguimiento e historia), **Datos** (datos del invitado y preferencias de aviso; "Editar" abre el mismo formulario de Agendar y pide editar Agendar), **Direcciones** (zona a mano o automática, editar, y alerta "Sin ubicación en el mapa"; sin zona sale "Fuera de cobertura"), **Pedidos** (todos, con liga al pedido), **Contactos** y **Beneficios**. Pendiente: las pestañas de empresas (Facturación y Contactos de la empresa) llegan con los convenios.
- Ficha: gasto total y ticket promedio junto a los indicadores; aviso de posible duplicado con "Fusionar aquí" (SuperUser y Administración); cuenta de la app con último acceso, "Invitar a la app" (abre WhatsApp con el texto de `AppInvitado.MensajeInvitacion`) y "Bloquear acceso" / "Desbloquear"; historia legible con filtro (todo, pedidos, visitas, tickets, avisos, contactos) y montos.
