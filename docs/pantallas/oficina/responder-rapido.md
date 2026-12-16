# Responder rápido

**Ruta:** `/responder-rapido` (en la demo, `/logistica/responder`) · **Pantalla:** `responder-rapido` · **Roles al arrancar:** Administración, Logística y Telemarketing editan; Gerencia ve.

Para contestar por teléfono o WhatsApp sin salir de una pantalla: si llegamos a la colonia del invitado, cuándo pasamos y cuánto cuesta su servicio. Todo lo calcula el API; la pantalla solo muestra y copia.

## Pestaña "¿Llegamos?"

- Se escribe un **CP o colonia** (al menos 3 letras) y "Buscar" (`GET /responder/llegamos?q=`).
- Un CP se busca exacto; una colonia, por parte del nombre, en la **Cobertura** de Operación (solo filas activas de zonas activas). Hasta 6 resultados, uno por CP y zona.
- **Sí llegamos:** colonias, "CP · alcaldía · zona", la ruta con su color, **Pasamos** (días de visita de la zona, con los de su núcleo) y **Próxima visita**, con dos fechas más. La fecha sale del mismo motor de agenda que Agendar (`/agenda/disponibilidad`): respeta corte, días inhábiles y cupo.
- **No llegamos:** "Por ahora no llegamos al CP 54690."
- **Copiar respuesta:** el texto listo para WhatsApp, por ejemplo "¡Sí llegamos a Portales Sur (CP 03300)! Pasamos martes y viernes. La próxima visita es el martes 15 de diciembre, o el viernes 18 de diciembre."
- **Agendar** abre Agendar (con permiso de editar Agendar).
- Al pie, la nota: "Después de las 13:00 ya no entra el mismo día…" (`Agenda.CorteMismoDia`).

## Pestaña "Precios y cotización"

- La lista de [Precios](precios.md) por grupo (con su ícono), plegable y con buscador de prenda.
- **+ / −** por prenda: de 1 en 1 por pieza y de 0.5 kg por kilo.
- **Descuento:** botones con las promociones activas de tipo porcentaje o monto ("Docena con 15%"), o un descuento escrito a mano en % o $. Uno a la vez. Una promoción de una línea solo descuenta esa línea; si no aplica (otra línea, no llega al mínimo) lo dice y no descuenta.
- **Barra de abajo:** prendas, subtotal, descuento y **Total**; "Copiar" copia la cotización ("*Cotización CleanCom* … *Total: $1,199*" más la nota de Precios), "Agendar" abre Agendar con las prendas de la cotización (`/agendar?prendas=12:2,15:3.5`, precio y cantidad); ahí cada prenda marca su línea y "Limpiar".
- "Editar precios" lleva a Precios (con permiso de editar Precios).

## Endpoints

- `GET /responder/llegamos?q=` (Responder rápido: View).
- `GET /precios`, `POST /precios/cotizar` (Responder rápido, Precios o App del invitado: View).

## Criterios de aceptación

- Un CP cubierto muestra la misma próxima fecha que Agendar para esa zona.
- Un CP fuera de la cobertura dice "No llegamos" y se puede copiar.
- La cotización suma en el API, aplica una promoción solo a su línea y avisa cuando no aplica.
- "Agendar" desde la cotización llega a Agendar con las prendas elegidas y sus líneas marcadas.
