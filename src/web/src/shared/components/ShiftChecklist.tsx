import { useQuery } from '@tanstack/react-query';
import { type Schemas } from '../api/client';
import { checklistFilesApi } from '../api/checklistApi';
import { formatDateTime } from '../utils/dates';
import { Loader } from './Loader';

type Checklist = Schemas['ShiftChecklistDto'];
type Moment = Schemas['ShiftChecklistMomentDto'];
type Answer = Schemas['ChecklistAnswerDto'];

/**
 * The checklist of one shift (docs/03-reglas-de-negocio.md, Checklist del turno): the start and the end, each point
 * with Bien or Con problemas, its comment and photo, what is missing and the notice that was sent.
 */
export function ShiftChecklist({ checklist, title }: { checklist: Checklist; title: string }) {
  return (
    <section className="card checklist-turno">
      <div className="card__header">
        <h2>{title}</h2>
      </div>
      <div className="checklist-turno__moments">
        <MomentView name="Inicio de turno" moment={checklist.start} />
        <MomentView name="Cierre de turno" moment={checklist.end} />
      </div>
    </section>
  );
}

/** The state of one moment in a badge: complete, with something missing, still in time or not due. */
export function momentState(m: Moment): { name: string; tone: string } {
  if (m.missing == null) return m.problems > 0 ? { name: `Completo · ${m.problems} con problemas`, tone: 'warning' } : { name: 'Completo', tone: 'success' };
  if (!m.due) return { name: m.done ? 'Subiendo fotos' : 'Pendiente', tone: '' };
  return { name: 'Incompleto', tone: 'danger' };
}

function MomentView({ name, moment }: { name: string; moment: Moment }) {
  const state = momentState(moment);
  return (
    <div className="checklist-turno__moment">
      <div className="checklist-turno__head">
        <strong>{name}</strong>
        <span className={`badge ${state.tone}`}>{state.name}</span>
        {moment.at && <span className="muted">{formatDateTime(moment.at)}</span>}
      </div>
      {moment.due && moment.missing && <p className="checklist-turno__missing">{capitalize(moment.missing)}.</p>}
      {moment.alertSentAt && (
        <p className="muted">
          Aviso del {formatDateTime(moment.alertSentAt)}: {moment.alertDetail}
        </p>
      )}
      {moment.answers.length > 0 && (
        <ul className="checklist-turno__answers">
          {moment.answers.map((a) => (
            <AnswerView key={a.itemId} answer={a} />
          ))}
        </ul>
      )}
    </div>
  );
}

function AnswerView({ answer }: { answer: Answer }) {
  const problem = answer.result === 'ConProblemas';
  return (
    <li className={problem ? 'problem' : ''}>
      {answer.photoId != null ? (
        <ChecklistPhoto id={answer.photoId} label={answer.itemName} />
      ) : (
        <span className="checklist-turno__nophoto">{answer.requiresPhoto ? 'Sin foto' : '—'}</span>
      )}
      <div>
        <div>
          <strong>{answer.itemName}</strong> <span className={`badge ${problem ? 'danger' : 'success'}`}>{problem ? 'Con problemas' : 'Bien'}</span>
        </div>
        {answer.comment && <div className="muted">{answer.comment}</div>}
      </div>
    </li>
  );
}

/** A photo of the checklist; the file needs the session, so it is fetched and shown as a local URL. */
function ChecklistPhoto({ id, label }: { id: number; label: string }) {
  const file = useQuery({
    queryKey: ['checklist', 'foto', id],
    queryFn: async () => URL.createObjectURL((await checklistFilesApi.photo(id)) as Blob),
    staleTime: Infinity,
  });
  return (
    <a href={file.data} target="_blank" rel="noreferrer" className="evidencia small" title={label}>
      {file.data ? <img src={file.data} alt={label} /> : file.isError ? <span className="muted">No disponible</span> : <Loader size="small" label="" />}
    </a>
  );
}

const capitalize = (text: string) => text.charAt(0).toUpperCase() + text.slice(1);
