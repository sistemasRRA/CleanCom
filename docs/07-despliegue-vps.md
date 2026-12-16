# Despliegue en el VPS

El API, la web, los procesos programados y la base de datos se alojan en el VPS que CleanCom ya tiene.

## Requisitos recomendados

| Recurso | Mínimo |
| --- | --- |
| CPU | 4 núcleos |
| RAM | 8 GB (SQL Server Express usa hasta unos 1.4 GB de caché) |
| Disco | 100 GB SSD |
| Sistema | Linux (Ubuntu 22.04 o 24.04 LTS) o Windows Server |

**Servidor actual:** AWS EC2 con Windows Server 2022 Datacenter, 16 GB de RAM, Intel Xeon Platinum 8259CL a 2.5 GHz (confirmado el 9 de diciembre de 2026).

## Componentes

| Componente | Cómo corre |
| --- | --- |
| API (.NET 10) | Servicio del sistema (systemd) o contenedor Docker |
| Web de oficina | Archivos estáticos servidos por el proxy |
| Proxy inverso | Nginx o Caddy, con HTTPS de Let's Encrypt; WebSockets habilitados para SignalR |
| SQL Server Express | Servicio en el mismo VPS (o contenedor oficial) |
| Archivos | Carpeta en disco configurada en el API (`Archivos__Ruta`; por omisión `archivos` junto al API). Fotos y firmas en `evidencias/aaaa/mm` |
| GraphHopper (motor de rutas) | Java 21 y GraphHopper 11.1 en el mismo servidor, solo en `localhost:8989`. Tarea programada "CleanCom GraphHopper" que arranca con Windows; el mapa de OpenStreetMap se actualiza cada cuatro semanas. Usa unos 4 GB. Instalación en `deploy/graphhopper/README.md`. El API lo usa con `Routing__TravelTimes=GraphHopper` |
| Hangfire | Dentro del proceso del API, en la misma base (esquema `hangfire`, que Hangfire crea y actualiza solo, fuera de las migraciones de EF Core). Panel en `api.<dominio>/hangfire`, solo SuperUser y Administración, abierto desde Usuarios › Procesos. Si se corren dos instancias del API, una sola con `Jobs__Run=true` |

## Dominios sugeridos

- `api.<dominio>`: API y SignalR.
- `oficina.<dominio>`: web de oficina.
- `s.<dominio>`: ligas cortas de seguimiento para invitados sin app.

La web se compila con `VITE_API_URL=https://api.<dominio>` y el API debe aceptar su origen en `Cors__Origins__0=https://oficina.<dominio>`. El proxy sirve `index.html` para cualquier ruta de `oficina.<dominio>`.

**Ligas públicas para clientes y tiendas.** La web también sirve, sin sesión, `/aviso-de-privacidad`, `/terminos-y-condiciones` y `/eliminar-cuenta`, en cualquier dirección donde se publique. Para no dar a los clientes una liga con "oficina", elegir una (ver pendientes):

1. **Sitio de CleanCom (recomendada):** `cleancom.mx/aviso-de-privacidad` (y las otras dos) redirige con 301 a `https://oficina.<dominio>/aviso-de-privacidad`, o el sitio muestra el texto leyendo `GET https://api.<dominio>/legal/aviso-de-privacidad` (público). El texto se sigue editando en Operación.
2. **Subdominio para clientes:** por ejemplo `clientes.<dominio>` en el DNS, apuntando al mismo VPS; en el proxy, el mismo sitio estático de la web (con `index.html` para cualquier ruta); y en el API un origen más: `Cors__Origins__1=https://clientes.<dominio>`.
3. **Tal cual:** `https://oficina.<dominio>/aviso-de-privacidad`; no hay que configurar nada.

## Respaldos

- Base de datos: respaldo completo diario y de registro de transacciones cada hora, copiados fuera del VPS.
- Archivos: sincronización diaria fuera del VPS.
- Prueba de restauración una vez al mes.

## Despliegue automático

GitHub Actions: al hacer merge a `main` se compila, se corren pruebas, se aplican migraciones y se publica en el VPS por SSH. Las apps móviles se compilan con EAS Build de Expo.

Estado:

- **Hecho:** `.github/workflows/ci.yml` corre en cada push a `main`, `feat/**` y `fix/**` y en cada PR a `main`. Compila el API y corre sus pruebas, compila la web y revisa los tipos de las dos apps.
- **Pendiente:** el workflow de publicación (migraciones y despliegue por SSH) espera los datos del VPS (ver `09-pendientes.md`).

## Monitoreo

- Verificación de disponibilidad externa (por ejemplo UptimeRobot) del API y la web.
- Registros con Serilog a archivo con rotación.
- Alerta si el disco pasa del 80% o la base de datos se acerca a los 10 GB de SQL Server Express.

## Ambientes

| Ambiente | Uso |
| --- | --- |
| Desarrollo | Local de cada desarrollador (SQL Server Express o en Docker), base `cleancom_dev` |
| Pruebas | En el VPS, base separada, para el piloto y revisión |
| Producción | En el VPS |
