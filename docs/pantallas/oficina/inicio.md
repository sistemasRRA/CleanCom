# Inicio

**Ruta nueva:** `/` (hecho) · **Rol:** todos los de oficina

Primera pantalla al entrar a la web de oficina: cómo va el día para el rol que entra.

## Contenido

- Saludo según la hora de Ciudad de México ("Buenos días", "Buenas tardes" desde las 12:00, "Buenas noches" desde las 19:00) con el nombre del usuario y la fecha de hoy. Si hoy es día inhábil, un aviso con el motivo.
- **Tu día:** tarjetas con un número que llevan a la pantalla donde se trabaja. Cada una sale solo si el rol puede ver su pantalla:

| Tarjeta | Se ve con | Qué muestra | Lleva a |
| --- | --- | --- | --- |
| Visitas de hoy | Panel del día o Rutas | Visitas cerradas contra programadas, con barra de avance; recolecciones y entregas | Panel del día (o Rutas) |
| Por resolver | Panel del día o Rutas | Pendientes de la bandeja del Panel del día (paradas de días pasados abiertas, listos sin entrega, mucho tiempo en planta) y rutas con alerta (atraso, horas extra, sin GPS, sin unidad) | Panel del día (o Rutas) |
| Cupo de la agenda | Agendar | Ocupado contra cupo de todas las rutas hoy y los 2 días siguientes; ámbar desde 85 % y rojo lleno | Agendar |
| Avisos de la app | Los mismos que la campana del menú | Avisos sin atender | Abre la campana |
| Llamar hoy | Clientes (CRM) | Invitados en "Llamar hoy" | Clientes (CRM) |
| Flota | Unidades | Unidades con algo por atender | Unidades |
| En planta | Pedidos o Tickets en planta | Pedidos en planta o listos | Pedidos (o Tickets en planta) |

- Las pantallas no se repiten aquí: están en el menú lateral, cada una con su ícono y, al pasar el mouse, una línea de para qué sirve. Con el menú colapsado quedan solo los íconos y el nombre sale al pasar el mouse. Abajo del menú: la campana, el modo claro u oscuro y el usuario (iniciales, nombre y rol) con "Mi contraseña" y "Cerrar sesión".
- Los números se actualizan cada minuto y al marcar un aviso como atendido.

## Reglas

- Cada número sale del mismo cálculo que la pantalla a la que lleva (Panel del día, agenda, campana, CRM, Unidades), para que nunca cuenten distinto.
- El API no manda los bloques de pantallas que el rol no ve (llegan en `null`), así que el Inicio no muestra datos de más.
- Se calcula ligero: del Panel del día solo las rutas de hoy y la bandeja de pendientes (sin la carga de 7 días, las últimas visitas ni la flota); de la campana y de "Llamar hoy" solo el conteo. "Llamar hoy" filtra en SQL a quienes podrían estar en la lista (sin "no contactar", sin fecha de contacto futura, y su zona se visita mañana o se mandó a llamar) y aplica la regla del CRM solo a esos. Con 2 rutas pasó de 84 consultas a 30.

## Endpoints

- `GET /inicio` (hecho): fecha de hoy, motivo si es inhábil y los bloques `operacion`, `cupo`, `avisosSinAtender`, `llamarHoy`, `unidadesConPendientes` y `pedidosEnPlanta`, cada uno en `null` si el rol no ve su pantalla. Solo pide sesión.
