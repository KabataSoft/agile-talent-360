import React, { useEffect, useState } from 'react';
import { apiFetch, useSession } from '../services/auth';
import { parseResponseOrThrow } from '../services/clientsApi';

interface User {
  id: number;
  userName: string;
  email: string;
  fullName: string;
  isActive: boolean;
  roles: string[];
}
const OPERATIONAL_ROLES = ['Gerencia', 'Comercial', 'Reclutamiento', 'Auditor'];
const API = import.meta.env.VITE_API_BASE_URL || '/api';
const EMPTY_FORM = { userName: '', email: '', fullName: '', password: '', role: 'Comercial' };
export const UsersPage: React.FC = () => {
  const session = useSession();
  // Users.Manage is administrator-only; retain the exact role identifier supplied by the server.
  const administratorRole = session?.roles.find(role => !OPERATIONAL_ROLES.includes(role));
  const roleOptions = [
    { value: administratorRole || '', label: 'Administrador' },
    ...OPERATIONAL_ROLES.map(role => ({ value: role, label: role })),
  ];
  const [users, setUsers] = useState<User[]>([]);
  const [form, setForm] = useState(EMPTY_FORM);
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState('');
  const [message, setMessage] = useState('');
  const load = async () => {
    const response = await apiFetch(`${API}/users`);
    setUsers(await parseResponseOrThrow<User[]>(response));
  };
  useEffect(() => {
    setBusy(true);
    load().catch(err => setError(err.message)).finally(() => setBusy(false));
  }, []);
  const mutate = async (path: string, method: string, payload: object) => {
    setBusy(true); setError(''); setMessage('');
    try {
      await parseResponseOrThrow<User>(await apiFetch(`${API}/users${path}`, {
        method, headers: { 'Content-Type': 'application/json' }, body: JSON.stringify(payload),
      }));
      setMessage('Cambio guardado.');
      await load();
      return true;
    } catch (err) {
      setError(err instanceof Error ? err.message : 'No fue posible guardar el cambio.');
      return false;
    } finally { setBusy(false); }
  };
  return <div className="space-y-6">
    <section className="bg-white rounded-2xl p-6 border border-slate-100 shadow-soft">
      <h2 className="text-xl font-bold text-slate-900">Usuarios</h2>
      <p className="text-sm text-slate-600 mt-2">Administración de cuentas individuales. Los cambios de rol o estado revocan las sesiones de la cuenta afectada.</p>
      {error && <p role="alert" className="mt-4 text-sm text-rose-700">{error}</p>}
      {message && <p role="status" className="mt-4 text-sm text-emerald-700">{message}</p>}
      <form className="mt-5 grid sm:grid-cols-2 gap-4" onSubmit={async event => {
        event.preventDefault();
        const payload = { ...form };
        setForm(value => ({ ...value, password: '' }));
        if (await mutate('', 'POST', payload)) setForm(EMPTY_FORM);
      }}>
        <h3 className="sm:col-span-2 font-semibold">Crear cuenta</h3>
        {(['userName', 'email', 'fullName', 'password'] as const).map(key =>
          <label key={key} className="text-sm text-slate-700">
            {{ userName: 'Usuario', email: 'Correo', fullName: 'Nombre completo', password: 'Contraseña inicial' }[key]}
            <input required disabled={busy} type={key === 'password' ? 'password' : key === 'email' ? 'email' : 'text'}
              minLength={key === 'password' ? 14 : undefined} autoComplete={key === 'password' ? 'new-password' : 'off'}
              value={form[key]} onChange={event => setForm(value => ({ ...value, [key]: event.target.value }))}
              className="mt-1 w-full border border-slate-200 p-2.5 rounded-xl" />
          </label>)}
        <p className="sm:col-span-2 text-xs text-slate-500">Contraseña de al menos 14 caracteres, con mayúscula, minúscula, número y símbolo. No se envían correos.</p>
        <label className="text-sm">Rol
          <select className="mt-1 w-full border p-2.5 rounded-xl" value={form.role} disabled={busy}
            onChange={event => setForm(value => ({ ...value, role: event.target.value }))}>
            {roleOptions.map(role => <option key={role.value} value={role.value} disabled={!role.value}>{role.label}</option>)}
          </select>
        </label>
        <button disabled={busy} className="self-end bg-[#6366F1] text-white rounded-xl p-3 disabled:opacity-50">Crear usuario</button>
      </form>
    </section>
    <section className="bg-white rounded-2xl p-6 border border-slate-100 shadow-soft overflow-x-auto">
      <h3 className="font-semibold mb-4">Cuentas registradas</h3>
      <p className="text-xs text-slate-500 mb-4">No puede modificar su propio rol o estado. No se permite desactivar al último administrador activo.</p>
      <table className="w-full text-sm text-left">
        <thead><tr>{['Usuario', 'Nombre / correo', 'Rol', 'Estado'].map(label => <th className="p-3" key={label}>{label}</th>)}</tr></thead>
        <tbody>{users.map(user => <tr key={user.id} className="border-t border-slate-100">
          <td className="p-3">{user.userName}{user.id === session?.id ? ' (usted)' : ''}</td>
          <td className="p-3">{user.fullName}<div className="text-xs text-slate-500">{user.email}</div></td>
          <td className="p-3"><select aria-label={`Rol de ${user.userName}`} value={user.roles[0] || ''} disabled={busy || user.id === session?.id}
            className="border rounded-lg p-2 disabled:opacity-50"
            onChange={event => { void mutate(`/${user.id}/role`, 'PUT', { role: event.target.value }); }}>
            {!roleOptions.some(role => role.value === user.roles[0]) && <option value={user.roles[0] || ''}>{user.roles.join(', ') || 'Sin rol'}</option>}
            {roleOptions.map(role => <option key={role.value} value={role.value} disabled={!role.value}>{role.label}</option>)}
          </select></td>
          <td className="p-3"><button disabled={busy || user.id === session?.id} className="border rounded-lg p-2 disabled:opacity-50"
            aria-label={`${user.isActive ? 'Desactivar' : 'Activar'} ${user.userName}`}
            onClick={() => { void mutate(`/${user.id}/active`, 'PUT', { isActive: !user.isActive }); }}>
            {user.isActive ? 'Activo · Desactivar' : 'Inactivo · Activar'}
          </button></td>
        </tr>)}</tbody>
      </table>
      {busy && <p role="status" className="text-xs p-3">Procesando…</p>}
    </section>
  </div>;
};
