# Precios

**Ruta:** `/precios` (en la demo, `/admin/precios`) · **Pantalla:** `precios` · **Roles al arrancar:** Administración edita; Gerencia y Telemarketing ven.

La lista de precios con la que se cotiza en [Responder rápido](responder-rapido.md) y en la app del invitado.

## Qué tiene

- **Descuentos y promociones del cotizador:** las promociones activas de tipo porcentaje o monto, que aparecen como botones al cotizar. Se editan en [Promociones](promociones.md).
- **Nota al final de cada cotización** (opcional, hasta 500 caracteres): se guarda en la configuración (`Cotizacion.Nota`) y va al final del texto copiado y en la app.
- **Grupos:** cada grupo es una **línea de servicio** (la misma que se elige al agendar). Ícono (emoji), nombre, ↑ ↓ y "Quitar grupo".
- **Prendas:** nombre, precio en pesos, por **pieza** o por **kg**, ↑ ↓ ✕ y "+ Agregar prenda".
- **+ Agregar grupo** crea una línea de servicio nueva (o reactiva la que tenía ese nombre).
- **Guardar precios** guarda todo junto, en el orden de la pantalla.
- **Regresar a la lista original** (con confirmación) vuelve a cargar la "Lista original 2026 AA".

## Reglas

- **Quitar grupo** da de baja su línea de servicio: deja de aparecer en Agendar y en la app. Una prenda quitada se da de baja (nunca se borra).
- Un grupo sin prendas no aparece al cotizar ni en la app.
- Dos grupos no pueden llamarse igual. Precio mayor que 0 y hasta $100,000.
- **Lista original:** la primera vez que arranca el API sin precios, carga la lista de la demo (MKT 2026 AA) y ordena las líneas: Tintorería, Planchado (antes Planchaduría), Lavandería, Blancos y hogar, Calzado (7shoes) (antes Calzado), Sastrería y Piel y especiales. Las líneas que no están en la lista quedan después, sin precios.

## Endpoints

- `GET /precios` (grupos, nota, promociones del cotizador y nombre de la lista original).
- `PUT /precios` `{ groups: [{ lineaServicioId, name, icon, items: [{ id, name, amount, unit }] }], note }` (Precios: Edit).
- `POST /precios/restaurar` (Precios: Edit).

## Criterios de aceptación

- Un cambio de precio se ve de inmediato en Responder rápido y en la app.
- Quitar un grupo lo quita también de las líneas de servicio de Agendar.
- "Regresar a la lista original" deja exactamente la lista de la demo.
