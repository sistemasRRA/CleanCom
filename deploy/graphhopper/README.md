# GraphHopper: tiempos por calle para las rutas

Motor de rutas libre que el API usa con `Routing:TravelTimes = GraphHopper`. Calcula los km y minutos por calle entre
paradas con el mapa de **OpenStreetMap** (extracto de México de Geofabrik), con sentidos, vueltas prohibidas y un costo
por cada vuelta. Corre en el mismo servidor que el API y solo responde en `localhost`. Regla en
[docs/03-reglas-de-negocio.md](../../docs/03-reglas-de-negocio.md), Rutas y optimización.

| Archivo | Qué es |
| --- | --- |
| `config.yml` | Configuración de GraphHopper 11.1: perfil `car` (el modelo de auto que trae GraphHopper, `car.json`, más los costos de vuelta), puerto 8989 en localhost |
| `cleancom_turns.json` | Segundos que cuesta cada vuelta: derecha 2, derecha cerrada 4, izquierda 6, izquierda cerrada 10. Vuelta en U: 60 (`config.yml`) |
| `install.ps1` | Instala todo y registra las tareas programadas |
| `update-map.ps1` | Descarga el mapa nuevo y reconstruye el grafo |

## Instalar (una vez)

1. Instalar **Java 21** (Eclipse Temurin JRE, `.msi` de https://adoptium.net), marcando "Set JAVA_HOME" y "Add to PATH".
2. Copiar esta carpeta al servidor y, en PowerShell **como Administrador**:
   ```powershell
   powershell -ExecutionPolicy Bypass -File .\install.ps1
   ```
   Instala en `C:\CleanCom\graphhopper`, descarga el jar (unos 50 MB) y el mapa de México (unos 650 MB) y construye el grafo.
   **La primera importación tarda:** en una prueba con 16 GB de RAM tomó 58 minutos, con un máximo de unos 7 GB de los
   8 asignados (`-ImportMemory`), y dejó un grafo de 1.7 GB en disco. Conviene hacerla fuera del horario de operación.
3. El script registra dos tareas programadas, que corren como SYSTEM:
   - **CleanCom GraphHopper:** el servidor, que arranca con Windows y usa 4 GB (`-ServerMemory`).
   - **CleanCom GraphHopper mapa:** actualiza el mapa cada cuatro semanas, el domingo a las 03:00.
4. Comprobar que responde: `Invoke-RestMethod http://localhost:8989/info` muestra la versión y la fecha del mapa.
5. En el API, poner `Routing__TravelTimes=GraphHopper` (variable de entorno) y reiniciarlo. La nota de la pantalla
   Rutas cambia a "Horas y km por calle (mapa de OpenStreetMap con GraphHopper)…".

Para volver a la línea recta basta con `Routing__TravelTimes=LineaRecta` y reiniciar el API.

## Lo que se midió (prueba del 9 de diciembre de 2026, mapa de México de ese día)

- El servidor arranca en unos 3 segundos con 4 GB, y cada trayecto tarda unos 8 ms: los 20 trayectos de una ruta de 4 paradas salen al instante.
- Leones → Roma (Álvaro Obregón 101): 8.7 km y 11 minutos con calles libres. En línea recta (× 1.4 a 18 km/h) el API estimaba unos 35 minutos.
- Un punto fuera del mapa responde 400 "Cannot find point" (ese trayecto va en línea recta); un perfil mal escrito responde 400 con otro mensaje (toda la ruta va en línea recta, con su alerta).
- Con el API real: la nota de Rutas cambia, Optimizar usa los tiempos por calle, los traslados quedan en `travel_legs` y, con GraphHopper apagado, lo ya guardado sigue sirviendo y lo nuevo cae a la línea recta con su alerta.

## Memoria del servidor (16 GB)

Hay que repartirla entre SQL Server Express (hasta unos 1.4 GB de caché), el API, GraphHopper (4 GB) y Windows. Mientras
se actualiza el mapa, el servidor de GraphHopper se detiene, así que la importación (8 GB) no se suma. Si
`logs\import.log` muestra falta de memoria (`OutOfMemoryError`), subir `-ImportMemory`. Si el servidor no arranca,
subir `-ServerMemory`.

## Cuando GraphHopper no está

El API no se detiene:
- **GraphHopper apagado o con error:** la ruta se calcula en línea recta y muestra "Horarios estimados en línea recta:
  el motor de rutas no respondió.".
- **Una dirección fuera de su mapa:** solo ese traslado va en línea recta, con el aviso "Algunos traslados se estimaron
  en línea recta…".

Los traslados que ya calculó quedan guardados en `travel_legs` (30 días, `Routing:CacheDays`).

## Tráfico

GraphHopper calcula con **calles libres**. Sus minutos se multiplican por `Ruta.FactorTrafico` (Operación; empieza en 1,
sin ajuste). **Con 1, los horarios salen muy optimistas para CDMX** (Leones → Roma en 11 minutos): antes de activar
GraphHopper en producción hay que poner un factor razonable y luego calibrarlo comparando el plan contra las llegadas reales de los choferes (ver
`docs/09-pendientes.md`). El factor aplica de inmediato, sin tocar GraphHopper.

## Cambiar el mapa o las vueltas

`cleancom_turns.json` y `config.yml` se leen al **importar**. Tras cambiarlos, correr `update-map.ps1` (lo detiene,
reconstruye y lo vuelve a iniciar). Si la importación falla, se queda el grafo anterior.

**Zonas conflictivas** (una glorieta, un cruce que se quiere evitar): se agregan como un área GeoJSON en el modelo,
con una regla que baja su prioridad. Por ejemplo, en `cleancom_turns.json`:
```json
"priority": [ { "if": "in_glorieta_insurgentes", "multiply_by": "0.3" } ],
"areas": { "type": "FeatureCollection", "features": [ { "type": "Feature", "id": "glorieta_insurgentes", "properties": {},
  "geometry": { "type": "Polygon", "coordinates": [[[-99.1630, 19.4240], [-99.1610, 19.4240], [-99.1610, 19.4220], [-99.1630, 19.4220], [-99.1630, 19.4240]]] } } ] }
```
Las coordenadas van como `[longitud, latitud]` y el polígono se cierra repitiendo el primer punto. `0.3` la evita
cuando hay otra opción razonable, y `0` la prohíbe. Después hay que volver a importar.
