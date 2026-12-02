import React, { useState } from 'react';
import { login } from '../../services/auth';

export const LoginScreen: React.FC<{ message?: string; onLogin: () => void }> = ({ message, onLogin }) => {
  const [userName, setUserName] = useState('');
  const [password, setPassword] = useState('');
  const [error, setError] = useState('');
  const [busy, setBusy] = useState(false);
  return (
    <main className="min-h-screen bg-[#090A1A] flex items-center justify-center p-6">
      <form className="bg-white rounded-2xl shadow-xl p-8 w-full max-w-md space-y-5" onSubmit={async event => {
        event.preventDefault();
        setBusy(true); setError('');
        const submittedPassword = password;
        setPassword('');
        try { await login(userName.trim(), submittedPassword); onLogin(); }
        catch (err) { setError(err instanceof Error && 'status' in err && err.status === 401
          ? 'No fue posible iniciar sesión con esos datos.' : err instanceof Error ? err.message : 'No fue posible iniciar sesión.'); }
        finally { setBusy(false); }
      }}>
        <h1 className="text-xl font-bold text-slate-900">Agile Talent 360</h1>
        <p className="text-sm text-slate-600">Inicie sesión con su cuenta individual.</p>
        {message && <p role="status" className="text-sm text-slate-600">{message}</p>}
        {error && <p role="alert" className="text-sm text-rose-700">{error}</p>}
        <label className="block text-sm">Usuario
          <input required autoComplete="username" value={userName} onChange={event => setUserName(event.target.value)} className="mt-1 w-full border rounded-xl p-3" />
        </label>
        <label className="block text-sm">Contraseña
          <input required type="password" autoComplete="current-password" value={password} onChange={event => setPassword(event.target.value)} className="mt-1 w-full border rounded-xl p-3" />
        </label>
        <button disabled={busy} className="w-full bg-[#6366F1] text-white rounded-xl p-3 disabled:opacity-50">{busy ? 'Validando…' : 'Iniciar sesión'}</button>
      </form>
    </main>
  );
};
