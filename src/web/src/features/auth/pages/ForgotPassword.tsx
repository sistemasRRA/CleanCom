import { type FormEvent, useState } from 'react';
import { Link } from 'react-router';
import { Logo } from '../../../shared/components/Brand';
import { Field } from '../../../shared/components/Form';
import { passwordResetApi } from '../services/authApi';

/** "¿Olvidaste tu contraseña?": asks for the link by email. Public page, /olvide-contrasena. */
export function ForgotPassword() {
  const [userName, setUserName] = useState('');
  const [error, setError] = useState<string | null>(null);
  const [sent, setSent] = useState(false);
  const [busy, setBusy] = useState(false);

  async function submit(e: FormEvent) {
    e.preventDefault();
    setError(null);
    setBusy(true);
    try {
      await passwordResetApi.request({ userName: userName.trim() });
      setSent(true);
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
          {sent ? (
            <div className="auth-form">
              <div>
                <Logo className="auth__logo" />
                <p className="muted">Revisa tu correo</p>
              </div>
              <p>
                Si <strong>{userName.trim()}</strong> tiene un correo registrado, te mandamos una liga para crear una contraseña nueva. Revisa también
                la carpeta de spam.
              </p>
              <p className="muted">Si no tienes correo registrado, pide a Administración una contraseña temporal.</p>
              <Link to="/" className="button primary">
                Volver a iniciar sesión
              </Link>
            </div>
          ) : (
            <form onSubmit={submit} className="auth-form">
              <div>
                <Logo className="auth__logo" />
                <p className="muted">Te mandamos por correo una liga para crear una contraseña nueva.</p>
              </div>
              <Field label="Usuario o correo">
                <input autoFocus autoComplete="username" value={userName} onChange={(e) => setUserName(e.target.value)} required />
              </Field>
              {error && <div className="alert error">{error}</div>}
              <button className="primary" disabled={busy}>
                {busy ? 'Enviando…' : 'Enviar liga'}
              </button>
              <Link to="/" className="auth__link">
                Volver a iniciar sesión
              </Link>
            </form>
          )}
        </div>
      </div>
    </main>
  );
}
