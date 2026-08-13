"use client";

import { useCallback, useEffect, useState, type FormEvent } from "react";
import { AdminShell } from "@/components/admin/AdminShell";
import { FormField } from "@/components/ui/FormField";
import { Modal } from "@/components/ui/Modal";
import { StatusBadge } from "@/components/ui/StatusBadge";
import {
  MedicalCatalogApiError,
  changeSpecialtyStatus,
  createSpecialty,
  getSpecialties,
  updateSpecialty,
} from "@/services/medical-catalog-api";
import type { Specialty } from "@/types/medical-catalog";
import styles from "../catalog.module.css";

export default function SpecialtiesAdminPage() {
  const [specialties, setSpecialties] = useState<Specialty[]>([]);
  const [search, setSearch] = useState("");
  const [appliedSearch, setAppliedSearch] = useState("");
  const [isLoading, setIsLoading] = useState(true);
  const [isSaving, setIsSaving] = useState(false);
  const [name, setName] = useState("");
  const [editingSpecialty, setEditingSpecialty] = useState<Specialty | null>(null);
  const [statusSpecialty, setStatusSpecialty] = useState<Specialty | null>(null);
  const [isFormOpen, setIsFormOpen] = useState(false);
  const [fieldError, setFieldError] = useState("");
  const [notice, setNotice] = useState("");
  const [error, setError] = useState("");

  const loadCatalog = useCallback(async () => {
    try {
      setSpecialties(await getSpecialties(appliedSearch));
    } catch (loadError) {
      setError(loadError instanceof MedicalCatalogApiError ? loadError.message : "No fue posible cargar las especialidades.");
    } finally {
      setIsLoading(false);
    }
  }, [appliedSearch]);

  useEffect(() => {
    let active = true;
    getSpecialties(appliedSearch)
      .then((items) => {
        if (active) setSpecialties(items);
      })
      .catch((loadError) => {
        if (!active) return;
        setError(loadError instanceof MedicalCatalogApiError ? loadError.message : "No fue posible cargar las especialidades.");
      })
      .finally(() => {
        if (active) setIsLoading(false);
      });
    return () => {
      active = false;
    };
  }, [appliedSearch]);

  function openCreate() {
    setEditingSpecialty(null);
    setName("");
    setFieldError("");
    setError("");
    setIsFormOpen(true);
  }

  function openEdit(specialty: Specialty) {
    setEditingSpecialty(specialty);
    setName(specialty.name);
    setFieldError("");
    setError("");
    setIsFormOpen(true);
  }

  async function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    setIsSaving(true);
    setFieldError("");
    setError("");
    try {
      if (editingSpecialty) {
        await updateSpecialty(editingSpecialty.id, name);
        setNotice("Especialidad actualizada correctamente.");
      } else {
        await createSpecialty(name);
        setNotice("Especialidad creada correctamente.");
      }
      setIsFormOpen(false);
      setIsLoading(true);
      await loadCatalog();
    } catch (saveError) {
      if (saveError instanceof MedicalCatalogApiError) {
        setFieldError(saveError.fieldErrors.name?.[0] ?? "");
        setError(saveError.message);
      } else {
        setError("No fue posible guardar la especialidad.");
      }
    } finally {
      setIsSaving(false);
    }
  }

  async function confirmStatusChange() {
    if (!statusSpecialty) return;
    setIsSaving(true);
    setError("");
    try {
      await changeSpecialtyStatus(statusSpecialty.id, !statusSpecialty.isActive);
      setNotice(statusSpecialty.isActive ? "Especialidad desactivada para nuevas asignaciones." : "Especialidad activada correctamente.");
      setStatusSpecialty(null);
      setIsLoading(true);
      await loadCatalog();
    } catch (statusError) {
      setError(statusError instanceof MedicalCatalogApiError ? statusError.message : "No fue posible cambiar el estado.");
    } finally {
      setIsSaving(false);
    }
  }

  return (
    <AdminShell>
      <div className={styles.page}>
        <header className={styles.pageHeader}>
          <div><p className={styles.eyebrow}>Catálogo médico · HU-04</p><h1>Especialidades</h1><p className={styles.description}>Mantén organizado el catálogo disponible para asignaciones y futuras citas.</p></div>
          <button className={styles.primaryButton} type="button" onClick={openCreate}>Crear especialidad</button>
        </header>
        {notice ? <p className={styles.notice} role="status">{notice}</p> : null}
        {error && !isFormOpen ? <p className={styles.errorNotice} role="alert">{error}</p> : null}
        <div className={styles.toolbar}>
          <form className={styles.search} role="search" onSubmit={(event) => { event.preventDefault(); setIsLoading(true); setAppliedSearch(search); }}>
            <input aria-label="Buscar especialidades" placeholder="Buscar por nombre" value={search} onChange={(event) => setSearch(event.target.value)} />
            <button className={styles.secondaryButton} type="submit">Buscar</button>
          </form>
          <span className={styles.count}>{specialties.length} registros</span>
        </div>
        <section className={styles.tableCard} aria-label="Listado de especialidades">
          {isLoading ? <div className={styles.loading} aria-live="polite">Cargando especialidades…</div> : specialties.length === 0 ? <div className={styles.empty}><h2>Aún no hay especialidades para mostrar</h2><p>Crea la primera especialidad o cambia los términos de búsqueda.</p></div> : <>
            <div className={styles.desktopTable}><table className={styles.table}><thead><tr><th>Especialidad</th><th>Médicos asociados</th><th>Estado</th><th><span className="sr-only">Acciones</span></th></tr></thead><tbody>{specialties.map((specialty) => <tr key={specialty.id}><td><strong>{specialty.name}</strong></td><td className={styles.muted}>{specialty.doctorCount}</td><td><StatusBadge isActive={specialty.isActive} /></td><td><div className={styles.rowActions}><button className={styles.textButton} type="button" onClick={() => openEdit(specialty)}>Editar</button><button className={styles.textButton} type="button" onClick={() => setStatusSpecialty(specialty)}>{specialty.isActive ? "Desactivar" : "Activar"}</button></div></td></tr>)}</tbody></table></div>
            <div className={styles.mobileCards}>{specialties.map((specialty) => <article className={styles.mobileCard} key={specialty.id}><div className={styles.cardTop}><div className={styles.identity}><strong>{specialty.name}</strong><span>{specialty.doctorCount} médicos asociados</span></div><StatusBadge isActive={specialty.isActive} /></div><div className={styles.rowActions}><button className={styles.textButton} type="button" onClick={() => openEdit(specialty)}>Editar</button><button className={styles.textButton} type="button" onClick={() => setStatusSpecialty(specialty)}>{specialty.isActive ? "Desactivar" : "Activar"}</button></div></article>)}</div>
          </>}
        </section>
      </div>

      <Modal isOpen={isFormOpen} title={editingSpecialty ? "Editar especialidad" : "Crear especialidad"} description="El nombre es obligatorio y debe ser único dentro de NERQIA." onClose={() => !isSaving && setIsFormOpen(false)}>
        <form className={styles.form} onSubmit={handleSubmit}>{error ? <p className={styles.errorNotice} role="alert">{error}</p> : null}<FormField id="specialtyName" label="Nombre" value={name} onChange={(event) => setName(event.target.value)} error={fieldError} required autoFocus /><div className={styles.formActions}><button className={styles.secondaryButton} type="button" onClick={() => setIsFormOpen(false)} disabled={isSaving}>Cancelar</button><button className={styles.primaryButton} type="submit" disabled={isSaving}>{isSaving ? "Guardando…" : "Guardar especialidad"}</button></div></form>
      </Modal>

      <Modal isOpen={Boolean(statusSpecialty)} title={statusSpecialty?.isActive ? "Desactivar especialidad" : "Activar especialidad"} description="Las relaciones existentes se conservarán." onClose={() => !isSaving && setStatusSpecialty(null)}>
        <p className={styles.confirmCopy}>{statusSpecialty?.isActive ? "La especialidad dejará de estar disponible para nuevas asignaciones y futuras citas." : "La especialidad volverá a estar disponible para nuevas asignaciones."}</p>
        <div className={styles.formActions}><button className={styles.secondaryButton} type="button" onClick={() => setStatusSpecialty(null)} disabled={isSaving}>Volver</button><button className={statusSpecialty?.isActive ? styles.dangerButton : styles.primaryButton} type="button" onClick={confirmStatusChange} disabled={isSaving}>{isSaving ? "Procesando…" : statusSpecialty?.isActive ? "Desactivar" : "Activar"}</button></div>
      </Modal>
    </AdminShell>
  );
}
