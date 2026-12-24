# Operación

**Ruta actual:** `/admin/operacion` · **Rol:** Administración

Reglas que mueven la agenda y el ruteo; todo cambio se aplica de inmediato. Los valores y su significado están en [reglas de negocio · Configuración](../../03-reglas-de-negocio.md#configuración).

## Se conserva

- Horarios y reglas: hora de corte (13:00), salida de la base (09:00), regreso máximo (18:00), regreso los sábados (14:00), turno mañana (09:00 a 13:00), turno tarde (13:00 a 18:00), comida (60 min desde 13:00), meta de recolecciones (10), cupo de paradas (14), capacidad de la unidad (140 prendas), días de proceso en tienda (3), minutos por recolección (15), entrega (10) y traslado o insumos (12), tolerancia GPS (300 m).
- Foto obligatoria en cada visita; el chofer registra las paradas en orden.
- Tiendas y bodegas: nombre, tipo (base, bodega / insumos, tienda 7clean), dirección; agregar y quitar. Arranca con Leones, la Bodega EXO y las 21 tiendas 7clean (migración `SeedTiendasYBodegas`); las que no traen ubicación se colocan con el mapa. La base (el lugar de tipo Base) es de donde salen y adonde regresan las rutas: siempre hay una sola, con coordenadas; no se desactiva ni cambia de tipo, y para moverla se editan su dirección y coordenadas ([reglas · Rutas y optimización](../../03-reglas-de-negocio.md#rutas-y-optimización)).
- Días de visita por zona (lunes a domingo), con nota de que las EXT siguen a su núcleo.
- Días inhábiles con fecha y motivo.
- Cobertura: CP, colonia, alcaldía y zona; búsqueda y alta (156 registros).
- Códigos postales: catálogo oficial de Correos de México (colonias y alcaldía por CP). SuperUser y Administración suben el TXT que se descarga de correosdemexico.gob.mx (por estado o todos); se puede repetir y lo que ya no venga se da de baja. Sirve para llenar colonia y alcaldía al capturar direcciones; la zona la sigue decidiendo Cobertura. El archivo no se guarda en el repositorio: sus términos prohíben distribuirlo.

## Mejora

- Reglas nuevas: corte de cambio de día (12:00), corte de cancelación (13:00 del día anterior), anticipación de fijas (7 días), umbrales del CRM (45 y 120 días), días de proceso por línea, días permitidos por etapa del pedido.
- Valores por ruta (cupo, regreso, capacidad).
- Tiempos aprendidos: sugerencia de minutos por tipo de parada con el promedio real medido por la app.
- "Llegué" sugerido al entrar al radio de la tolerancia GPS.
- Historial de cambios y cambios programados a partir de una fecha.
- **Pestaña Reglas:** buscador (por descripción, clave o valor, sin importar acentos; "/" lo enfoca) y los valores en grupos con nombre (Agenda y cortes, Rutas y tiempos, Chofer y visitas, Flota, Planta, CRM, Promociones, App del invitado y acceso, Correo), con un índice a la izquierda para saltar a cada grupo. Al bajar, las pestañas de Operación y el buscador se quedan arriba, el índice marca el grupo que se está viendo y escribir en el buscador sube a los resultados. Cada renglón: la descripción, el valor a la derecha, "se ajusta por ruta", el cambio programado ("cambia a 14:00 el …") y desde cuándo vale; la clave técnica sale al pasar el mouse. Clic en el renglón abre la regla: el valor con el campo de su tipo (reloj para horas, dos relojes para un rango, interruptor para sí o no, número, etiquetas para correos, mapa para coordenadas), "Antes → después" mientras cambia, programar desde una fecha, nota y el historial plegado. Sin permiso de editar, el mismo diálogo solo muestra el valor y el historial. Las reglas que se ajustan por ruta (cupo de paradas, meta de recolecciones, regreso máximo y regreso del sábado) dicen en el renglón qué ruta tiene valor propio ("por ruta: F 16 · K general") y en el diálogo traen "Por ruta": cada ruta activa con su valor o "general (14)" y "Cambiar", que abre esa ruta en la pestaña Rutas (`?ruta=ID`). En Rutas, un campo vacío dice qué valor general usa.
- Editor de zonas en mapa: dibujar polígonos partiendo de la cobertura por CP. Hecho el dibujo en el mapa (ver Zonas abajo); falta partir de la cobertura por CP.
- Días de visita corregidos al máster en la migración (zona 1 lunes y jueves, zona 2 martes y viernes, zona 3 miércoles y sábado).

## Endpoints

- `GET /configuracion`, `PUT /configuracion` (con fecha de vigencia opcional), `GET /configuracion/historial?key=`.
- `GET|POST|PUT|DELETE /lugares`, `/zonas`, `/dias-inhabiles`, `/cobertura`; `PUT /zonas/{id}/dias`.
- `GET|POST|PUT /rutas`, `/tipos-parada`, `/lineas-servicio`, `/motivos?type=`.
- `GET /formas-pago?activas=` (solo sesión), `POST|PUT /formas-pago` (Edit de Operación): las formas de pago de referencia, en Operación › Otros catálogos (orden, nombre, activa). Reglas en [Cobro](../../03-reglas-de-negocio.md#cobro).
- Las **líneas de servicio** son también los grupos de [Precios](precios.md): ahí se les pone ícono y orden, y agregar o quitar un grupo agrega o da de baja la línea.
- `GET|POST|PUT /checklist-chofer` (ver: View de Operación; cambiar: Edit): los puntos del checklist del turno del chofer. Pestaña Operación › Checklist del chofer: la tabla de puntos (orden, punto y ayuda, si se pide al iniciar o al cerrar, foto y cámara, activo) y, arriba, `Checklist.ToleranciaMinutos` y `Checklist.CorreosAviso` para cambiarlos ahí mismo. Reglas en [Checklist del turno](../../03-reglas-de-negocio.md#checklist-del-turno).
- `GET /codigos-postales/{cp}` (colonias del CP), `GET /codigos-postales?search=`, `GET /codigos-postales/resumen`: solo sesión. `POST /codigos-postales/importar` (multipart, campo `file`): solo SuperUser y Administración.
- `GET|POST /legal` (ver: View de Operación; publicar: Edit): pestaña Operación › Documentos legales. Por documento (Aviso de privacidad, Términos y condiciones): la versión vigente, "Ver página pública" y "Publicar nueva versión" (título, texto con vista previa y "Pedir que lo acepten otra vez"), y la tabla de versiones. El texto admite `# título`, `## sección`, `- viñeta` y una línea en blanco entre párrafos. Reglas en [Documentos legales](../../03-reglas-de-negocio.md#documentos-legales).

Leer catálogos solo pide sesión iniciada (los usan todas las pantallas y apps); cambiarlos y ver la configuración pide permiso sobre Operación. `DELETE` siempre es baja lógica (lugares, zonas, días inhábiles y cobertura); nada se borra de la base. Los polígonos se envían como lista de vértices `{lat, lng}` y el API los cierra y orienta para `geography`; al leerlos devuelve cada vértice una vez, sin repetir el primero al final.

Zonas: arriba de la tabla, un mapa de OpenStreetMap con los polígonos de las zonas activas en el color de su ruta. Al editar una zona, el polígono se dibuja en el mapa: clic para agregar un vértice al final, arrastrar un vértice para moverlo o clic en él para quitarlo, y arrastrar el punto pequeño entre dos vértices para agregar uno en medio; también "Deshacer último" y "Borrar polígono". Las demás zonas se ven de fondo. Debajo quedan las coordenadas en texto (un vértice por renglón), sincronizadas con el mapa, para pegarlas. Si los lados se cruzan, el API lo rechaza con su mensaje.

Lugares: la ubicación se captura en un solo campo "latitud, longitud" con el mapa de OpenStreetMap (el mismo de Agendar y Paradas fijas): con la dirección escrita el pin se coloca solo y se arrastra al lugar; también acepta el link completo de Google Maps. Al guardar, la web lo convierte en `lat` y `lng`.
