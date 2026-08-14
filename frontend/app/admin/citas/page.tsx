"use client";

import { useCallback, useEffect, useState } from "react";
import { AdminShell } from "@/components/admin/AdminShell";
import { AppointmentStatusBadge } from "@/components/appointments/AppointmentStatusBadge";
import { Modal } from "@/components/ui/Modal";
import { adminCancelAppointment, FinalReleaseApiError, getAdminAppointments } from "@/services/final-release-api";
import type { ReceptionAppointment } from "@/types/final-release";
import styles from "../../finalization.module.css";

const formatDate = (value: string) => new Intl.DateTimeFormat("es-DO", { dateStyle: "medium", timeStyle: "short" }).format(new Date(value));

export default function AdminAppointmentsPage() {
  const [date, setDate] = useState("");
  const [search, setSearch] = useState("");
  const [appliedSearch, setAppliedSearch] = useState("");
  const [appointments, setAppointments] = useState<ReceptionAppointment[]>([]);
  const [selected, setSelected] = useState<ReceptionAppointment | null>(null);
  const [isLoading, setIsLoading] = useState(true);
  const [isSaving, setIsSaving] = useState(false);
  const [notice, setNotice] = useState("");
  const [error, setError] = useState("");

  const load = useCallback(async () => {
    await Promise.resolve();
    setIsLoading(true); setError("");
    try { setAppointments(await getAdminAppointments(date, appliedSearch)); }
    catch (loadError) { setError(loadError instanceof FinalReleaseApiError ? loadError.message : "No fue posible cargar las citas."); }
    finally { setIsLoading(false); }
  }, [date, appliedSearch]);
  useEffect(() => {
    let active = true;
    getAdminAppointments(date, appliedSearch)
      .then((items) => { if (active) setAppointments(items); })
      .catch((loadError) => { if (active) setError(loadError instanceof FinalReleaseApiError ? loadError.message : "No fue posible cargar las citas."); })
      .finally(() => { if (active) setIsLoading(false); });
    return () => { active = false; };
  }, [date, appliedSearch]);

  async function cancel() {
    if (!selected) return;
    setIsSaving(true); setError("");
    try { await adminCancelAppointment(selected.id); setNotice("Cita cancelada y conservada en el historial."); setSelected(null); await load(); }
    catch (actionError) { setError(actionError instanceof FinalReleaseApiError ? actionError.message : "No fue posible cancelar la cita."); }
    finally { setIsSaving(false); }
  }

  return <AdminShell><div className={styles.page}>
    <header className={styles.pageHeader}><div><p className={styles.eyebrow}>Citas y estados</p><h1>Supervisión de agenda</h1><p className={styles.description}>Consulta el flujo operativo completo. Las cancelaciones cambian el estado y nunca eliminan físicamente una cita.</p></div><div className={styles.metric}><strong>{appointments.length}</strong><span>citas encontradas</span></div></header>
    {notice ? <p className={styles.notice} role="status">{notice}</p> : null}{error ? <p className={styles.error} role="alert">{error}</p> : null}
    <form className={styles.filters} onSubmit={(event) => { event.preventDefault(); setIsLoading(true); setAppliedSearch(search); }}><label className={styles.field}><span>Fecha opcional</span><input id="admin-appointment-date" type="date" value={date} onChange={(event) => { setIsLoading(true); setDate(event.target.value); }} /></label><label className={styles.field}><span>Buscar</span><input id="admin-appointment-search" value={search} onChange={(event) => setSearch(event.target.value)} placeholder="Paciente, médico, especialidad o ID" /></label><button className={styles.primaryButton} type="submit">Buscar</button></form>
    <section className={styles.cardGrid}>{isLoading ? <div className={styles.empty}>Cargando citas…</div> : appointments.length === 0 ? <div className={styles.empty}><strong>No hay citas para mostrar.</strong></div> : appointments.map((appointment) => <article className={styles.card} key={appointment.id}><div className={styles.cardTop}><div className={styles.identity}><strong>{appointment.patientName}</strong><span>{appointment.patientEmail}</span></div><AppointmentStatusBadge status={appointment.status} /></div><dl className={styles.details}><div><dt>Fecha y hora</dt><dd>{formatDate(appointment.startsAt)}</dd></div><div><dt>Médico</dt><dd>{appointment.doctorName}</dd></div><div><dt>Especialidad</dt><dd>{appointment.specialtyName}</dd></div></dl>{appointment.status === "Programada" ? <div className={styles.actions}><button className={styles.dangerButton} type="button" onClick={() => setSelected(appointment)}>Cancelar cita</button></div> : null}</article>)}</section>
    <Modal isOpen={Boolean(selected)} title="Confirmar cancelación" description="La cita se conservará con estado Cancelada y su horario será liberado." onClose={() => !isSaving && setSelected(null)}><div className={styles.modalForm}><p>{selected?.patientName} · {selected ? formatDate(selected.startsAt) : ""}</p><div className={styles.modalActions}><button className={styles.secondaryButton} type="button" onClick={() => setSelected(null)}>Volver</button><button className={styles.dangerButton} type="button" onClick={() => void cancel()} disabled={isSaving}>{isSaving ? "Cancelando…" : "Cancelar cita"}</button></div></div></Modal>
  </div></AdminShell>;
}
