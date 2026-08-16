"use client";

import { useCallback, useEffect, useState, type FormEvent } from "react";
import { AdminShell } from "@/components/admin/AdminShell";
import { Modal } from "@/components/ui/Modal";
import {
  createStaffUser,
  deleteAdminUser,
  FinalReleaseApiError,
  getAdminUsers,
  setAdminUserActive,
  updateAdminUser,
} from "@/services/final-release-api";
import type {
  AdminUser,
  CreateStaffUserInput,
  UpdateAdminUserInput,
} from "@/types/final-release";
import type { UserRole } from "@/types/auth";
import styles from "../../finalization.module.css";

const emptyForm: CreateStaffUserInput = {
  firstName: "",
  lastName: "",
  email: "",
  phoneNumber: "",
  password: "",
  role: "Recepcionista",
};

const emptyEditForm: UpdateAdminUserInput = {
  firstName: "",
  lastName: "",
  email: "",
  phoneNumber: "",
  role: "Recepcionista",
};

export default function AdminUsersPage() {
  const [users, setUsers] = useState<AdminUser[]>([]);
  const [role, setRole] = useState("");
  const [search, setSearch] = useState("");
  const [appliedSearch, setAppliedSearch] = useState("");

  const [form, setForm] = useState<CreateStaffUserInput>(emptyForm);
  const [editForm, setEditForm] =
    useState<UpdateAdminUserInput>(emptyEditForm);

  const [isFormOpen, setIsFormOpen] = useState(false);
  const [editUser, setEditUser] = useState<AdminUser | null>(null);
  const [statusUser, setStatusUser] = useState<AdminUser | null>(null);
  const [deleteUser, setDeleteUser] = useState<AdminUser | null>(null);

  const [isLoading, setIsLoading] = useState(true);
  const [isSaving, setIsSaving] = useState(false);
  const [notice, setNotice] = useState("");
  const [error, setError] = useState("");

  const load = useCallback(async () => {
    await Promise.resolve();

    setIsLoading(true);
    setError("");

    try {
      setUsers(await getAdminUsers(role, appliedSearch));
    } catch (loadError) {
      setError(
        loadError instanceof FinalReleaseApiError
          ? loadError.message
          : "No fue posible cargar los usuarios.",
      );
    } finally {
      setIsLoading(false);
    }
  }, [role, appliedSearch]);

  useEffect(() => {
    let active = true;

    getAdminUsers(role, appliedSearch)
      .then((items) => {
        if (active) setUsers(items);
      })
      .catch((loadError) => {
        if (!active) return;

        setError(
          loadError instanceof FinalReleaseApiError
            ? loadError.message
            : "No fue posible cargar los usuarios.",
        );
      })
      .finally(() => {
        if (active) setIsLoading(false);
      });

    return () => {
      active = false;
    };
  }, [role, appliedSearch]);

  async function submit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();

    setIsSaving(true);
    setError("");

    try {
      await createStaffUser(form);

      setNotice(`Usuario ${form.role} creado correctamente.`);
      setForm(emptyForm);
      setIsFormOpen(false);

      await load();
    } catch (saveError) {
      setError(
        saveError instanceof FinalReleaseApiError
          ? saveError.message
          : "No fue posible crear el usuario.",
      );
    } finally {
      setIsSaving(false);
    }
  }

  function openEdit(user: AdminUser) {
    setError("");
    setNotice("");
    setEditUser(user);

    setEditForm({
      firstName: user.firstName,
      lastName: user.lastName,
      email: user.email,
      phoneNumber: user.phoneNumber ?? "",
      role: user.role,
    });
  }

  async function submitEdit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();

    if (!editUser) return;

    setIsSaving(true);
    setError("");

    try {
      await updateAdminUser(editUser.id, editForm);

      setNotice("Usuario actualizado correctamente.");
      setEditUser(null);

      await load();
    } catch (saveError) {
      setError(
        saveError instanceof FinalReleaseApiError
          ? saveError.message
          : "No fue posible actualizar el usuario.",
      );
    } finally {
      setIsSaving(false);
    }
  }

  async function changeStatus() {
    if (!statusUser) return;

    setIsSaving(true);
    setError("");

    try {
      await setAdminUserActive(
        statusUser.id,
        !statusUser.isActive,
      );

      setNotice(
        statusUser.isActive
          ? "Usuario desactivado y acceso bloqueado."
          : "Usuario reactivado.",
      );

      setStatusUser(null);
      await load();
    } catch (saveError) {
      setError(
        saveError instanceof FinalReleaseApiError
          ? saveError.message
          : "No fue posible cambiar el estado.",
      );
    } finally {
      setIsSaving(false);
    }
  }

  async function removeUser() {
    if (!deleteUser) return;

    setIsSaving(true);
    setError("");

    try {
      await deleteAdminUser(deleteUser.id);

      setNotice("Usuario eliminado definitivamente.");
      setDeleteUser(null);

      await load();
    } catch (saveError) {
      setError(
        saveError instanceof FinalReleaseApiError
          ? saveError.message
          : "No fue posible eliminar el usuario.",
      );
    } finally {
      setIsSaving(false);
    }
  }

  const roleLocked =
    editUser?.role === "Paciente"
    || editUser?.role === "Medico";

  const modalOpen =
    isFormOpen
    || Boolean(editUser)
    || Boolean(statusUser)
    || Boolean(deleteUser);

  return (
    <AdminShell>
      <div className={styles.page}>
        <header className={styles.pageHeader}>
          <div>
            <p className={styles.eyebrow}>Usuarios y pacientes</p>
            <h1>Accesos del sistema</h1>
            <p className={styles.description}>
              Consulta, edita y administra pacientes y personal del sistema.
            </p>
          </div>

          <button
            className={styles.primaryButton}
            type="button"
            onClick={() => {
              setError("");
              setIsFormOpen(true);
            }}
          >
            Crear personal
          </button>
        </header>

        {notice ? (
          <p className={styles.notice} role="status">
            {notice}
          </p>
        ) : null}

        {error && !modalOpen ? (
          <p className={styles.error} role="alert">
            {error}
          </p>
        ) : null}

        <form
          className={styles.filters}
          onSubmit={(event) => {
            event.preventDefault();
            setIsLoading(true);
            setAppliedSearch(search);
          }}
        >
          <label className={styles.field}>
            <span>Rol</span>
            <select
              id="user-role-filter"
              value={role}
              onChange={(event) => {
                setIsLoading(true);
                setRole(event.target.value);
              }}
            >
              <option value="">Todos</option>
              <option>Paciente</option>
              <option>Medico</option>
              <option>Recepcionista</option>
              <option>Administrador</option>
            </select>
          </label>

          <label className={styles.field}>
            <span>Buscar</span>
            <input
              id="user-search"
              value={search}
              onChange={(event) => setSearch(event.target.value)}
              placeholder="Nombre o correo"
            />
          </label>

          <button className={styles.primaryButton} type="submit">
            Buscar
          </button>
        </form>

        <section
          className={styles.cardGrid}
          aria-label="Usuarios administrados"
        >
          {isLoading ? (
            <div className={styles.empty}>Cargando usuarios…</div>
          ) : users.length === 0 ? (
            <div className={styles.empty}>
              <strong>No hay usuarios para estos filtros.</strong>
            </div>
          ) : (
            users.map((user) => (
              <article className={styles.card} key={user.id}>
                <div className={styles.cardTop}>
                  <div className={styles.identity}>
                    <strong>
                      {user.firstName} {user.lastName}
                    </strong>
                    <span>{user.email}</span>
                    <span>
                      {user.phoneNumber || "Sin teléfono"}
                    </span>
                  </div>

                  <span
                    className={
                      user.isActive
                        ? styles.statusActive
                        : styles.statusInactive
                    }
                  >
                    {user.isActive ? "Activo" : "Inactivo"}
                  </span>
                </div>

                <dl className={styles.details}>
                  <div>
                    <dt>Rol</dt>
                    <dd>{user.role}</dd>
                  </div>

                  <div>
                    <dt>Acceso</dt>
                    <dd>
                      {user.isActive ? "Permitido" : "Bloqueado"}
                    </dd>
                  </div>
                </dl>

                <div className={styles.actions}>
                  <button
                    className={styles.secondaryButton}
                    type="button"
                    onClick={() => openEdit(user)}
                  >
                    Editar
                  </button>

                  <button
                    className={
                      user.isActive
                        ? styles.dangerButton
                        : styles.primaryButton
                    }
                    type="button"
                    onClick={() => {
                      setError("");
                      setStatusUser(user);
                    }}
                  >
                    {user.isActive ? "Desactivar" : "Activar"}
                  </button>

                  <button
                    className={styles.dangerButton}
                    type="button"
                    onClick={() => {
                      setError("");
                      setDeleteUser(user);
                    }}
                  >
                    Eliminar
                  </button>
                </div>
              </article>
            ))
          )}
        </section>

        <Modal
          isOpen={isFormOpen}
          title="Crear usuario de personal"
          description="Administración puede crear cuentas de recepción o administración."
          onClose={() => !isSaving && setIsFormOpen(false)}
        >
          <form
            className={styles.modalForm}
            onSubmit={submit}
          >
            {error ? (
              <p className={styles.error} role="alert">
                {error}
              </p>
            ) : null}

            <div className={styles.formGrid}>
              <label className={styles.field}>
                <span>Nombre</span>
                <input
                  value={form.firstName}
                  onChange={(event) =>
                    setForm({
                      ...form,
                      firstName: event.target.value,
                    })
                  }
                  required
                />
              </label>

              <label className={styles.field}>
                <span>Apellido</span>
                <input
                  value={form.lastName}
                  onChange={(event) =>
                    setForm({
                      ...form,
                      lastName: event.target.value,
                    })
                  }
                  required
                />
              </label>

              <label className={`${styles.field} ${styles.full}`}>
                <span>Correo</span>
                <input
                  type="email"
                  value={form.email}
                  onChange={(event) =>
                    setForm({
                      ...form,
                      email: event.target.value,
                    })
                  }
                  required
                />
              </label>

              <label className={styles.field}>
                <span>Teléfono</span>
                <input
                  value={form.phoneNumber}
                  onChange={(event) =>
                    setForm({
                      ...form,
                      phoneNumber: event.target.value,
                    })
                  }
                />
              </label>

              <label className={styles.field}>
                <span>Rol</span>
                <select
                  value={form.role}
                  onChange={(event) =>
                    setForm({
                      ...form,
                      role: event.target.value as Extract<
                        UserRole,
                        "Recepcionista" | "Administrador"
                      >,
                    })
                  }
                >
                  <option>Recepcionista</option>
                  <option>Administrador</option>
                </select>
              </label>

              <label className={`${styles.field} ${styles.full}`}>
                <span>Contraseña inicial</span>
                <input
                  type="password"
                  minLength={10}
                  value={form.password}
                  onChange={(event) =>
                    setForm({
                      ...form,
                      password: event.target.value,
                    })
                  }
                  required
                />
              </label>
            </div>

            <div className={styles.modalActions}>
              <button
                className={styles.secondaryButton}
                type="button"
                onClick={() => setIsFormOpen(false)}
                disabled={isSaving}
              >
                Volver
              </button>

              <button
                className={styles.primaryButton}
                type="submit"
                disabled={isSaving}
              >
                {isSaving ? "Creando…" : "Crear usuario"}
              </button>
            </div>
          </form>
        </Modal>

        <Modal
          isOpen={Boolean(editUser)}
          title="Editar usuario"
          description="Actualiza los datos del usuario seleccionado."
          onClose={() => !isSaving && setEditUser(null)}
        >
          <form
            className={styles.modalForm}
            onSubmit={submitEdit}
          >
            {error ? (
              <p className={styles.error} role="alert">
                {error}
              </p>
            ) : null}

            <div className={styles.formGrid}>
              <label className={styles.field}>
                <span>Nombre</span>
                <input
                  value={editForm.firstName}
                  onChange={(event) =>
                    setEditForm({
                      ...editForm,
                      firstName: event.target.value,
                    })
                  }
                  required
                  minLength={2}
                  maxLength={80}
                />
              </label>

              <label className={styles.field}>
                <span>Apellido</span>
                <input
                  value={editForm.lastName}
                  onChange={(event) =>
                    setEditForm({
                      ...editForm,
                      lastName: event.target.value,
                    })
                  }
                  required
                  minLength={2}
                  maxLength={80}
                />
              </label>

              <label className={`${styles.field} ${styles.full}`}>
                <span>Correo</span>
                <input
                  type="email"
                  value={editForm.email}
                  onChange={(event) =>
                    setEditForm({
                      ...editForm,
                      email: event.target.value,
                    })
                  }
                  required
                  maxLength={256}
                />
              </label>

              <label className={styles.field}>
                <span>Teléfono</span>
                <input
                  value={editForm.phoneNumber ?? ""}
                  onChange={(event) =>
                    setEditForm({
                      ...editForm,
                      phoneNumber: event.target.value,
                    })
                  }
                  maxLength={30}
                />
              </label>

              <label className={styles.field}>
                <span>Rol</span>

                <select
                  value={editForm.role}
                  disabled={roleLocked}
                  onChange={(event) =>
                    setEditForm({
                      ...editForm,
                      role: event.target.value as UserRole,
                    })
                  }
                >
                  {roleLocked ? (
                    <option>{editForm.role}</option>
                  ) : (
                    <>
                      <option>Recepcionista</option>
                      <option>Administrador</option>
                    </>
                  )}
                </select>
              </label>
            </div>

            {roleLocked ? (
              <p className={styles.muted}>
                El rol de pacientes y médicos se conserva para proteger
                sus relaciones clínicas.
              </p>
            ) : null}

            <div className={styles.modalActions}>
              <button
                className={styles.secondaryButton}
                type="button"
                onClick={() => setEditUser(null)}
                disabled={isSaving}
              >
                Volver
              </button>

              <button
                className={styles.primaryButton}
                type="submit"
                disabled={isSaving}
              >
                {isSaving ? "Guardando…" : "Guardar cambios"}
              </button>
            </div>
          </form>
        </Modal>

        <Modal
          isOpen={Boolean(statusUser)}
          title={
            statusUser?.isActive
              ? "Desactivar usuario"
              : "Activar usuario"
          }
          description="La cuenta y sus relaciones se conservarán."
          onClose={() => !isSaving && setStatusUser(null)}
        >
          <div className={styles.modalForm}>
            {error ? (
              <p className={styles.error} role="alert">
                {error}
              </p>
            ) : null}

            <p>
              {statusUser?.isActive
                ? "El acceso del usuario quedará bloqueado."
                : "El usuario recuperará acceso según su rol."}
            </p>

            <div className={styles.modalActions}>
              <button
                className={styles.secondaryButton}
                type="button"
                onClick={() => setStatusUser(null)}
                disabled={isSaving}
              >
                Volver
              </button>

              <button
                className={
                  statusUser?.isActive
                    ? styles.dangerButton
                    : styles.primaryButton
                }
                type="button"
                onClick={() => void changeStatus()}
                disabled={isSaving}
              >
                Confirmar
              </button>
            </div>
          </div>
        </Modal>

        <Modal
          isOpen={Boolean(deleteUser)}
          title="Eliminar usuario"
          description="La eliminación definitiva solo se permite cuando no existen datos históricos asociados."
          onClose={() => !isSaving && setDeleteUser(null)}
        >
          <div className={styles.modalForm}>
            {error ? (
              <p className={styles.error} role="alert">
                {error}
              </p>
            ) : null}

            <p>
              ¿Deseas eliminar definitivamente a{" "}
              <strong>
                {deleteUser?.firstName} {deleteUser?.lastName}
              </strong>
              ?
            </p>

            <div className={styles.modalActions}>
              <button
                className={styles.secondaryButton}
                type="button"
                onClick={() => setDeleteUser(null)}
                disabled={isSaving}
              >
                Volver
              </button>

              <button
                className={styles.dangerButton}
                type="button"
                onClick={() => void removeUser()}
                disabled={isSaving}
              >
                {isSaving
                  ? "Eliminando…"
                  : "Eliminar definitivamente"}
              </button>
            </div>
          </div>
        </Modal>
      </div>
    </AdminShell>
  );
}