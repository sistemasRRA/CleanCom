import { type FormEvent, useState } from 'react';
import { Link, useSearchParams } from 'react-router';
import { Logo } from '../../../shared/components/Brand';
import { Field } from '../../../shared/components/Form';
import { passwordResetApi } from '../services/authApi';

/** The page the email link opens (/restablecer-contrasena?token=…): the new password. Public page. */
export function ResetPassword() {
  const [params] = useSearchParams();
  const token = params.get('token') ?? '';
  const [next, setNext] = useState('');
  const [confirmation, setConfirmation] = useState('');
  const [error, setError] = useState<string | null>(null);
  const [done, setDone] = useState(false);
  const [busy, setBusy] = useState(false);

  async function submit(e: FormEvent) {
    e.preventDefault();
    setError(null);
    if (next !== confirmation) {
      setError('La confirmación no coincide con la contraseña nueva.');
      return;
    }
    setBusy(true);
    try {
      await passwordResetApi.reset({ token, newPassword: next });
      setDone(true);
    } catch (err) {
      setError((err as Error).message);
    } finally {
      setBusy(false);
    }
  }

  return (
    <main className="auth">
      <div className="card">
        <div className="card__body">
          {done ? (
            <div className="auth-form">
              <div>
                <Logo className="auth__logo" />
                <p className="muted">Contraseña actualizada</p>
              </div>
              <p>Ya puedes entrar con tu contraseña nueva. Por seguridad, cerramos tus sesiones abiertas en otros equipos.</p>
              <Link to="/" className="button primary">
                Iniciar sesión
              </Link>
            </div>
          ) : !token ? (
            <div className="auth-form">
              <Logo className="auth__logo" />
              <div className="alert error">La liga no está completa. Ábrela de nuevo desde el correo o pide otra.</div>
              <Link to="/olvide-contrasena" className="auth__link">
                Pedir otra liga
              </Link>
            </div>
          ) : (
            <form onSubmit={submit} className="auth-form">
              <div>
                <Logo className="auth__logo" />
                <p className="muted">Crea tu contraseña nueva.</p>
              </div>
              <Field label="Contraseña nueva" hint="Mínimo 8 caracteres.">
                <input
                  type="password"
                  autoFocus
                  autoComplete="new-password"
                  minLength={8}
                  value={next}
                  onChange={(e) => setNext(e.target.value)}
                  required
                />
              </Field>
              <Field label="Confirma la contraseña nueva">
                <input type="password" autoComplete="new-password" value={confirmation} onChange={(e) => setConfirmation(e.target.value)} required />
              </Field>
              {error && <div className="alert error">{error}</div>}
              <button className="primary" disabled={busy}>
                {busy ? 'Guardando…' : 'Guardar contraseña'}
              </button>
              <Link to="/olvide-contrasena" className="auth__link">
                Pedir otra liga
              </Link>
            </form>
          )}
        </div>
      </div>
    </main>
  );
}
