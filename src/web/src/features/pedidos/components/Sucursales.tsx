import { useQuery } from '@tanstack/react-query';
import type { Schemas } from '../../../shared/api/client';
import { sucursalFilesApi } from '../../../shared/api/sucursalApi';
import { Loader } from '../../../shared/components/Loader';
import { formatDateTime } from '../../../shared/utils/dates';

const KIND: Record<Schemas['HandoffKind'], string> = {
  EntregaEnSucursal: 'Entregó en sucursal',
  RecibeDeSucursal: 'Recibió de sucursal',
};

/** Where the chofer left the pedido and where they took it from, with the photos of how it was handed over. */
export function Sucursales({ handoffs }: { handoffs: Schemas['PedidoHandoffDto'][] }) {
  if (handoffs.length === 0) return null;
  return (
    <>
      <h3 className="form-section">Sucursal</h3>
      <ul className="visit-list">
        {handoffs.map((h) => (
          <li key={h.id} className="visit">
            <div className="visit__main">
              <strong>{KIND[h.kind]}</strong>
              <span>{h.label}</span>
              <span>{h.lugarName}</span>
              <span className="muted">Ruta {h.rutaCode}</span>
              <span className={`badge ${h.photos.length > 0 ? 'success' : 'warning'}`}>
                {h.photos.length === 0 ? 'Sin foto' : `${h.photos.length} foto${h.photos.length === 1 ? '' : 's'}`}
              </span>
            </div>
            <div className="visit__details">
              {[formatDateTime(h.at), h.distanceMeters != null && `a ${h.distanceMeters} m de la sucursal`].filter(Boolean).join(' · ')}
            </div>
            {h.notes && <div className="visit__note">Notas: {h.notes}</div>}
            {h.photos.length > 0 && (
              <div className="evidencias">
                {h.photos.map((id) => (
                  <HandoffPhoto key={id} id={id} label={`${KIND[h.kind]} ${h.lugarName}`} />
                ))}
              </div>
            )}
          </li>
        ))}
      </ul>
    </>
  );
}

/** A photo of the handoff; the file needs the session, so it is fetched and shown as a local URL. */
function HandoffPhoto({ id, label }: { id: number; label: string }) {
  const file = useQuery({
    queryKey: ['sucursal', 'foto', id],
    queryFn: async () => URL.createObjectURL((await sucursalFilesApi.photo(id)) as Blob),
    staleTime: Infinity,
  });
  return (
    <a href={file.data} target="_blank" rel="noreferrer" className="evidencia" title={label}>
      {file.data ? <img src={file.data} alt={label} /> : file.isError ? <span className="muted">No disponible</span> : <Loader size="small" label="" />}
      <span>Foto</span>
    </a>
  );
}
