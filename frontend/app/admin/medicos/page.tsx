"use client";

import { useCallback, useEffect, useState, type FormEvent } from "react";
import { AdminShell } from "@/components/admin/AdminShell";
import { FormField } from "@/components/ui/FormField";
import { Modal } from "@/components/ui/Modal";
import { StatusBadge } from "@/components/ui/StatusBadge";
import {
  MedicalCatalogApiError,
  changeDoctorStatus,
  createDoctor,
  getDoctors,
  getSpecialties,
  updateDoctor,
} from "@/services/medical-catalog-api";
import type { Doctor, Specialty } from "@/types/medical-catalog";
import styles from "../catalog.module.css";

type DoctorForm = {
  firstName: string;
  lastName: string;
  email: string;
  phoneNumber: string;
  password: string;
  confirmPassword: string;
  specialtyIds: string[];
};

const emptyForm: DoctorForm = {
  firstName: "",
  lastName: "",
  email: "",
  phoneNumber: "",
  password: "",
  confirmPassword: "",
  specialtyIds: [],
};

export default function DoctorsAdminPage() {
  const [doctors, setDoctors] = useState<Doctor[]>([]);
  const [specialties, setSpecialties] = useState<Specialty[]>([]);
  const [search, setSearch] = useState("");
  const [appliedSearch, setAppliedSearch] = useState("");
  const [isLoading, setIsLoading] = useState(true);
  const [isSaving, setIsSaving] = useState(false);
  const [form, setForm] = useState<DoctorForm>(emptyForm);
  const [editingDoctor, setEditingDoctor] = useState<Doctor | null>(null);
  const [isFormOpen, setIsFormOpen] = useState(false);
  const [statusDoctor, setStatusDoctor] = useState<Doctor | null>(null);
  const [fieldErrors, setFieldErrors] = useState<Record<string, string[]>>({});
  const [notice, setNotice] = useState("");
  const [error, setError] = useState("");

  const loadCatalog = useCallback(async () => {
    try {
      const [doctorItems, specialtyItems] = await Promise.all([
        getDoctors(appliedSearch),
        getSpecialties(),
      ]);
      setDoctors(doctorItems);
      setSpecialties(specialtyItems);
    } catch (loadError) {
      setError(
        loadError instanceof MedicalCatalogApiError
          ? loadError.message
          : "No fue posible cargar los médicos.",
      );
    } finally {
      setIsLoading(false);
    }
  }, [appliedSearch]);

  useEffect(() => {
    let active = true;
    Promise.all([getDoctors(appliedSearch), getSpecialties()])
      .then(([doctorItems, specialtyItems]) => {
        if (!active) return;
        setDoctors(doctorItems);
        setSpecialties(specialtyItems);
      })
      .catch((loadError) => {
        if (!active) return;
        setError(
          loadError instanceof MedicalCatalogApiError
            ? loadError.message
            : "No fue posible cargar los médicos.",
        );
      })
      .finally(() => {
        if (active) setIsLoading(false);
      });
    return () => {
      active = false;
    };
  }, [appliedSearch]);

  function openCreate() {
    setEditingDoctor(null);
    setForm(emptyForm);
    setFieldErrors({});
    setError("");
    setIsFormOpen(true);
  }

  function openEdit(doctor: Doctor) {
    setEditingDoctor(doctor);
    setForm({
      firstName: doctor.firstName,
      lastName: doctor.lastName,
      email: doctor.email,
      phoneNumber: doctor.phoneNumber ?? "",
      password: "",
      confirmPassword: "",
      specialtyIds: doctor.specialties.map((specialty) => specialty.id),
    });
    setFieldErrors({});
    setError("");
    setIsFormOpen(true);
  }

  function toggleSpecialty(id: string) {
    setForm((current) => ({
      ...current,
      specialtyIds: current.specialtyIds.includes(id)
        ? current.specialtyIds.filter((item) => item !== id)
        : [...current.specialtyIds, id],
    }));
  }

  async function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    setIsSaving(true);
    setFieldErrors({});
    setError("");

    try {
      if (editingDoctor) {
        await updateDoctor(editingDoctor.id, {
          firstName: form.firstName,
          lastName: form.lastName,
          email: form.email,
          phoneNumber: form.phoneNumber,
          specialtyIds: form.specialtyIds,
        });
        setNotice("Cambios del médico guardados correctamente.");
      } else {
        await createDoctor(form);
        setNotice("Médico creado con acceso seguro de Identity.");
      }
      setIsFormOpen(false);
      setIsLoading(true);
      await loadCatalog();
    } catch (saveError) {
      if (saveError instanceof MedicalCatalogApiError) {
        setFieldErrors(saveError.fieldErrors);
        setError(saveError.message);
      } else {
        setError("No fue posible guardar el médico.");
      }
    } finally {
      setIsSaving(false);
    }
  }

  async function confirmStatusChange() {
    if (!statusDoctor) return;
    setIsSaving(true);
    setError("");
    try {
      await changeDoctorStatus(statusDoctor.id, !statusDoctor.isActive);
      setNotice(
        statusDoctor.isActive
          ? "Médico desactivado. Su acceso y nuevas asignaciones quedaron bloqueados."
          : "Médico activado correctamente.",
      );
      setStatusDoctor(null);
      setIsLoading(true);
      await loadCatalog();
    } catch (statusError) {
      setError(
        statusError instanceof MedicalCatalogApiError
          ? statusError.message
          : "No fue posible cambiar el estado del médico.",
      );
    } finally {
      setIsSaving(false);
    }
  }

  return (
    <AdminShell>
      <div className={styles.page}>
        <header className={styles.pageHeader}>
          <div>
            <p className={styles.eyebrow}>Catálogo médico · HU-03</p>
            <h1>Médicos</h1>
            <p className={styles.description}>
              Administra perfiles, accesos y especialidades sin eliminar el historial relacionado.
            </p>
          </div>
          <button className={styles.primaryButton} type="button" onClick={openCreate}>
            Crear médico
          </button>
        </header>

        {notice ? <p className={styles.notice} role="status">{notice}</p> : null}
        {error && !isFormOpen ? <p className={styles.errorNotice} role="alert">{error}</p> : null}

        <div className={styles.toolbar}>
          <form
            className={styles.search}
            role="search"
            onSubmit={(event) => {
              event.preventDefault();
              setIsLoading(true);
              setAppliedSearch(search);
            }}
          >
            <input
              aria-label="Buscar médicos"
              placeholder="Buscar por nombre o correo"
              value={search}
              onChange={(event) => setSearch(event.target.value)}
            />
            <button className={styles.secondaryButton} type="submit">Buscar</button>
          </form>
          <span className={styles.count}>{doctors.length} registros</span>
        </div>

        <section className={styles.tableCard} aria-label="Listado de médicos">
          {isLoading ? (
            <div className={styles.loading} aria-live="polite">Cargando médicos…</div>
          ) : doctors.length === 0 ? (
            <div className={styles.empty}>
              <h2>Aún no hay médicos para mostrar</h2>
              <p>Crea el primer perfil o cambia los términos de búsqueda.</p>
            </div>
          ) : (
            <>
              <div className={styles.desktopTable}>
                <table className={styles.table}>
                  <thead><tr><th>Médico</th><th>Teléfono</th><th>Especialidades</th><th>Estado</th><th><span className="sr-only">Acciones</span></th></tr></thead>
                  <tbody>
                    {doctors.map((doctor) => (
                      <tr key={doctor.id}>
                        <td><div className={styles.identity}><strong>{`${doctor.firstName} ${doctor.lastName}`}</strong><span>{doctor.email}</span></div></td>
                        <td className={styles.muted}>{doctor.phoneNumber}</td>
                        <td><SpecialtyChips doctor={doctor} /></td>
                        <td><StatusBadge isActive={doctor.isActive} /></td>
                        <td><div className={styles.rowActions}><button className={styles.textButton} type="button" onClick={() => openEdit(doctor)}>Editar</button><button className={styles.textButton} type="button" onClick={() => setStatusDoctor(doctor)}>{doctor.isActive ? "Desactivar" : "Activar"}</button></div></td>
                      </tr>
                    ))}
                  </tbody>
                </table>
              </div>
              <div className={styles.mobileCards}>
                {doctors.map((doctor) => (
                  <article className={styles.mobileCard} key={doctor.id}>
                    <div className={styles.cardTop}><div className={styles.identity}><strong>{`${doctor.firstName} ${doctor.lastName}`}</strong><span>{doctor.email}</span></div><StatusBadge isActive={doctor.isActive} /></div>
                    <p className={styles.muted}>{doctor.phoneNumber}</p>
                    <SpecialtyChips doctor={doctor} />
                    <div className={styles.rowActions}><button className={styles.textButton} type="button" onClick={() => openEdit(doctor)}>Editar</button><button className={styles.textButton} type="button" onClick={() => setStatusDoctor(doctor)}>{doctor.isActive ? "Desactivar" : "Activar"}</button></div>
                  </article>
                ))}
              </div>
            </>
          )}
        </section>
      </div>

      <Modal
        isOpen={isFormOpen}
        title={editingDoctor ? "Editar médico" : "Crear médico"}
        description={editingDoctor ? "Actualiza los datos y las asignaciones del profesional." : "La cuenta se creará automáticamente con rol Médico y contraseña protegida por Identity."}
        onClose={() => !isSaving && setIsFormOpen(false)}
      >
        <form className={styles.form} onSubmit={handleSubmit}>
          {error ? <p className={styles.errorNotice} role="alert">{error}</p> : null}
          <div className={styles.formGrid}>
            <FormField id="firstName" label="Nombre" value={form.firstName} onChange={(event) => setForm({ ...form, firstName: event.target.value })} error={fieldErrors.firstName?.[0]} required />
            <FormField id="lastName" label="Apellido" value={form.lastName} onChange={(event) => setForm({ ...form, lastName: event.target.value })} error={fieldErrors.lastName?.[0]} required />
            <FormField className={styles.fullField} id="doctorEmail" label="Correo" type="email" value={form.email} onChange={(event) => setForm({ ...form, email: event.target.value })} error={fieldErrors.email?.[0]} required />
            <FormField className={styles.fullField} id="phoneNumber" label="Teléfono" type="tel" value={form.phoneNumber} onChange={(event) => setForm({ ...form, phoneNumber: event.target.value })} error={fieldErrors.phoneNumber?.[0]} required />
            {!editingDoctor ? <><FormField id="doctorPassword" label="Contraseña inicial" type="password" value={form.password} onChange={(event) => setForm({ ...form, password: event.target.value })} error={fieldErrors.password?.[0]} hint="Mínimo 10 caracteres con mayúscula, minúscula, número y símbolo." required /><FormField id="doctorConfirmPassword" label="Confirmar contraseña" type="password" value={form.confirmPassword} onChange={(event) => setForm({ ...form, confirmPassword: event.target.value })} error={fieldErrors.confirmPassword?.[0]} required /></> : null}
          </div>
          <fieldset className={styles.specialties}>
            <legend>Especialidades</legend>
            {specialties.length === 0 ? <p className={styles.muted}>No hay especialidades registradas.</p> : specialties.map((specialty) => {
              const selected = form.specialtyIds.includes(specialty.id);
              const disabled = !specialty.isActive && !selected;
              return <label className={styles.checkbox} key={specialty.id}><input type="checkbox" checked={selected} disabled={disabled} onChange={() => toggleSpecialty(specialty.id)} /><span>{specialty.name}{!specialty.isActive ? " · Inactiva" : ""}</span></label>;
            })}
          </fieldset>
          {fieldErrors.specialtyIds?.[0] ? <p className={styles.fieldError} role="alert">{fieldErrors.specialtyIds[0]}</p> : null}
          <div className={styles.formActions}><button className={styles.secondaryButton} type="button" onClick={() => setIsFormOpen(false)} disabled={isSaving}>Cancelar</button><button className={styles.primaryButton} type="submit" disabled={isSaving}>{isSaving ? "Guardando…" : "Guardar médico"}</button></div>
        </form>
      </Modal>

      <Modal isOpen={Boolean(statusDoctor)} title={statusDoctor?.isActive ? "Desactivar médico" : "Activar médico"} description="Esta acción conserva el perfil y todas sus relaciones." onClose={() => !isSaving && setStatusDoctor(null)}>
        <p className={styles.confirmCopy}>{statusDoctor?.isActive ? "El médico no podrá iniciar sesión ni recibir nuevas citas mientras permanezca inactivo." : "El médico recuperará el acceso y podrá volver a recibir nuevas asignaciones."}</p>
        <div className={styles.formActions}><button className={styles.secondaryButton} type="button" onClick={() => setStatusDoctor(null)} disabled={isSaving}>Volver</button><button className={statusDoctor?.isActive ? styles.dangerButton : styles.primaryButton} type="button" onClick={confirmStatusChange} disabled={isSaving}>{isSaving ? "Procesando…" : statusDoctor?.isActive ? "Desactivar" : "Activar"}</button></div>
      </Modal>
    </AdminShell>
  );
}

function SpecialtyChips({ doctor }: { doctor: Doctor }) {
  if (doctor.specialties.length === 0) return <span className={styles.muted}>Sin asignaciones</span>;
  return <div className={styles.chips}>{doctor.specialties.map((specialty) => <span className={specialty.isActive ? styles.chip : styles.inactiveChip} key={specialty.id}>{specialty.name}</span>)}</div>;
}
