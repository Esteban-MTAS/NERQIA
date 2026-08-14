"use client";

import { useCallback, useEffect, useState, type FormEvent } from "react";
import { AdminShell } from "@/components/admin/AdminShell";
import { Modal } from "@/components/ui/Modal";
import { createStaffUser, FinalReleaseApiError, getAdminUsers, setAdminUserActive } from "@/services/final-release-api";
import type { AdminUser, CreateStaffUserInput } from "@/types/final-release";
import type { UserRole } from "@/types/auth";
import styles from "../../finalization.module.css";

const emptyForm: CreateStaffUserInput = { firstName: "", lastName: "", email: "", phoneNumber: "", password: "", role: "Recepcionista" };

export default function AdminUsersPage() {
  const [users, setUsers] = useState<AdminUser[]>([]);
  const [role, setRole] = useState("");
  const [search, setSearch] = useState("");
  const [appliedSearch, setAppliedSearch] = useState("");
  const [form, setForm] = useState<CreateStaffUserInput>(emptyForm);
  const [isFormOpen, setIsFormOpen] = useState(false);
  const [statusUser, setStatusUser] = useState<AdminUser | null>(null);
  const [isLoading, setIsLoading] = useState(true);
  const [isSaving, setIsSaving] = useState(false);
  const [notice, setNotice] = useState("");
  const [error, setError] = useState("");

  const load = useCallback(async () => {
    await Promise.resolve();
    setIsLoading(true); setError("");
    try { setUsers(await getAdminUsers(role, appliedSearch)); }
    catch (loadError) { setError(loadError instanceof FinalReleaseApiError ? loadError.message : "No fue posible cargar los usuarios."); }
    finally { setIsLoading(false); }
  }, [role, appliedSearch]);
  useEffect(() => {
    let active = true;
    getAdminUsers(role, appliedSearch)
      .then((items) => { if (active) setUsers(items); })
      .catch((loadError) => { if (active) setError(loadError instanceof FinalReleaseApiError ? loadError.message : "No fue posible cargar los usuarios."); })
      .finally(() => { if (active) setIsLoading(false); });
    return () => { active = false; };
  }, [role, appliedSearch]);

  async function submit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault(); setIsSaving(true); setError("");
    try { await createStaffUser(form); setNotice(`Usuario ${form.role} creado con contraseña protegida por Identity.`); setForm(emptyForm); setIsFormOpen(false); await load(); }
    catch (saveError) { setError(saveError instanceof FinalReleaseApiError ? saveError.message : "No fue posible crear el usuario."); }
    finally { setIsSaving(false); }
  }
  async function changeStatus() {
    if (!statusUser) return;
    setIsSaving(true); setError("");
    try { await setAdminUserActive(statusUser.id, !statusUser.isActive); setNotice(statusUser.isActive ? "Usuario desactivado y sesiones revocadas." : "Usuario reactivado."); setStatusUser(null); await load(); }
    catch (saveError) { setError(saveError instanceof FinalReleaseApiError ? saveError.message : "No fue posible cambiar el estado."); }
    finally { setIsSaving(false); }
  }

  return <AdminShell><div className={styles.page}>
    <header className={styles.pageHeader}><div><p className={styles.eyebrow}>Usuarios y pacientes</p><h1>Accesos del sistema</h1><p className={styles.description}>Consulta pacientes y personal, crea usuarios de recepción o administración y desactiva accesos sin borrar relaciones históricas.</p></div><button className={styles.primaryButton} type="button" onClick={() => setIsFormOpen(true)}>Crear personal</button></header>
    {notice ? <p className={styles.notice} role="status">{notice}</p> : null}{error && !isFormOpen ? <p className={styles.error} role="alert">{error}</p> : null}
    <form className={styles.filters} onSubmit={(event) => { event.preventDefault(); setIsLoading(true); setAppliedSearch(search); }}><label className={styles.field}><span>Rol</span><select id="user-role-filter" value={role} onChange={(event) => { setIsLoading(true); setRole(event.target.value); }}><option value="">Todos</option><option>Paciente</option><option>Medico</option><option>Recepcionista</option><option>Administrador</option></select></label><label className={styles.field}><span>Buscar</span><input id="user-search" value={search} onChange={(event) => setSearch(event.target.value)} placeholder="Nombre o correo" /></label><button className={styles.primaryButton} type="submit">Buscar</button></form>
    <section className={styles.cardGrid} aria-label="Usuarios administrados">{isLoading ? <div className={styles.empty}>Cargando usuarios…</div> : users.length === 0 ? <div className={styles.empty}><strong>No hay usuarios para estos filtros.</strong></div> : users.map((user) => <article className={styles.card} key={user.id}><div className={styles.cardTop}><div className={styles.identity}><strong>{`${user.firstName} ${user.lastName}`}</strong><span>{user.email}</span><span>{user.phoneNumber || "Sin teléfono"}</span></div><span className={user.isActive ? styles.statusActive : styles.statusInactive}>{user.isActive ? "Activo" : "Inactivo"}</span></div><dl className={styles.details}><div><dt>Rol</dt><dd>{user.role}</dd></div><div><dt>Acceso</dt><dd>{user.isActive ? "Permitido" : "Bloqueado"}</dd></div></dl><div className={styles.actions}><button className={user.isActive ? styles.dangerButton : styles.primaryButton} type="button" onClick={() => setStatusUser(user)}>{user.isActive ? "Desactivar" : "Activar"}</button></div></article>)}</section>
    <Modal isOpen={isFormOpen} title="Crear usuario de personal" description="Solo Administración puede crear cuentas de recepción o administración." onClose={() => !isSaving && setIsFormOpen(false)}><form className={styles.modalForm} onSubmit={submit}>{error ? <p className={styles.error} role="alert">{error}</p> : null}<div className={styles.formGrid}><label className={styles.field}><span>Nombre</span><input id="staff-first-name" value={form.firstName} onChange={(event) => setForm({ ...form, firstName: event.target.value })} required /></label><label className={styles.field}><span>Apellido</span><input id="staff-last-name" value={form.lastName} onChange={(event) => setForm({ ...form, lastName: event.target.value })} required /></label><label className={`${styles.field} ${styles.full}`}><span>Correo</span><input id="staff-email" type="email" value={form.email} onChange={(event) => setForm({ ...form, email: event.target.value })} required /></label><label className={styles.field}><span>Teléfono</span><input id="staff-phone" value={form.phoneNumber} onChange={(event) => setForm({ ...form, phoneNumber: event.target.value })} /></label><label className={styles.field}><span>Rol</span><select id="staff-role" value={form.role} onChange={(event) => setForm({ ...form, role: event.target.value as Extract<UserRole, "Recepcionista" | "Administrador"> })}><option>Recepcionista</option><option>Administrador</option></select></label><label className={`${styles.field} ${styles.full}`}><span>Contraseña inicial</span><input id="staff-password" type="password" minLength={10} value={form.password} onChange={(event) => setForm({ ...form, password: event.target.value })} required /></label></div><div className={styles.modalActions}><button className={styles.secondaryButton} type="button" onClick={() => setIsFormOpen(false)} disabled={isSaving}>Volver</button><button className={styles.primaryButton} type="submit" disabled={isSaving}>{isSaving ? "Creando…" : "Crear usuario"}</button></div></form></Modal>
    <Modal isOpen={Boolean(statusUser)} title={statusUser?.isActive ? "Desactivar usuario" : "Activar usuario"} description="La cuenta y sus relaciones se conservarán." onClose={() => !isSaving && setStatusUser(null)}><div className={styles.modalForm}><p>{statusUser?.isActive ? "El acceso y las sesiones activas quedarán bloqueados." : "El usuario recuperará acceso según su rol."}</p><div className={styles.modalActions}><button className={styles.secondaryButton} type="button" onClick={() => setStatusUser(null)}>Volver</button><button className={statusUser?.isActive ? styles.dangerButton : styles.primaryButton} type="button" onClick={() => void changeStatus()} disabled={isSaving}>Confirmar</button></div></div></Modal>
  </div></AdminShell>;
}
