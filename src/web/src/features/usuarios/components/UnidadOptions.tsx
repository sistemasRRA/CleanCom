import { useUnidadesActivas } from '../../unidades';

/** Options of the usual unidad of a chofer: the active unidades in service. */
export function UnidadOptions() {
  const unidades = useUnidadesActivas();
  return (
    <>
      <option value="">Sin unidad habitual</option>
      {unidades.data?.unidades
        .filter((u) => u.state === 'Activa')
        .map((u) => (
          <option key={u.id} value={u.id}>
            {u.plate} · {u.brand} {u.model}
          </option>
        ))}
    </>
  );
}
