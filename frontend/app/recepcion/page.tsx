"use client";

import { useCallback, useEffect, useState, type FormEvent } from "react";
import { AppointmentShell } from "@/components/appointments/AppointmentShell";
import { AppointmentStatusBadge } from "@/components/appointments/AppointmentStatusBadge";
import { Modal } from "@/components/ui/Modal";
import {
  FinalReleaseApiError,
  getReceptionAppointments,
  getReceptionDoctors,
  getReceptionSlots,
  getReceptionSpecialties,
  receptionCancel,
  receptionCheckIn,
  receptionNoShow,
  receptionReschedule,
} from "@/services/final-release-api";
import type { AvailabilitySlot, BookingDoctor, BookingSpecialty } from "@/types/appointments";
import type { ReceptionAppointment } from "@/types/final-release";
import styles from "../finalization.module.css";

const localDate = () => {
  const value = new Date();
  value.setMinutes(value.getMinutes() - value.getTimezoneOffset());
  return value.toISOString().slice(0, 10);
};
const formatDate = (value: string) => new Intl.DateTimeFormat("es-DO", { dateStyle: "medium" }).format(new Date(value));
const formatTime = (value: string) => new Intl.DateTimeFormat("es-DO", { hour: "numeric", minute: "2-digit" }).format(new Date(value));

export default function ReceptionPage() {
  const [date, setDate] = useState(localDate());
  const [search, setSearch] = useState("");
  const [appliedSearch, setAppliedSearch] = useState("");
  const [appointments, setAppointments] = useState<ReceptionAppointment[]>([]);
  const [isLoading, setIsLoading] = useState(true);
  const [isSaving, setIsSaving] = useState(false);
  const [notice, setNotice] = useState("");
  const [error, setError] = useState("");
  const [confirmAction, setConfirmAction] = useState<{ type: "cancel" | "no-show"; appointment: ReceptionAppointment } | null>(null);
  const [rescheduling, setRescheduling] = useState<ReceptionAppointment | null>(null);
  const [specialties, setSpecialties] = useState<BookingSpecialty[]>([]);
  const [doctors, setDoctors] = useState<BookingDoctor[]>([]);
  const [slots, setSlots] = useState<AvailabilitySlot[]>([]);
  const [specialtyId, setSpecialtyId] = useState("");
  const [doctorId, setDoctorId] = useState("");
  const [newDate, setNewDate] = useState(localDate());
  const [slotId, setSlotId] = useState("");

  const load = useCallback(async () => {
    await Promise.resolve();
    setIsLoading(true);
    setError("");
    try {
      setAppointments(await getReceptionAppointments(date, appliedSearch));
    } catch (loadError) {
      setError(loadError instanceof FinalReleaseApiError ? loadError.message : "No fue posible cargar la recepción.");
    } finally {
      setIsLoading(false);
    }
  }, [date, appliedSearch]);

  useEffect(() => {
    let active = true;
    getReceptionAppointments(date, appliedSearch)
      .then((items) => { if (active) setAppointments(items); })
      .catch((loadError) => { if (active) setError(loadError instanceof FinalReleaseApiError ? loadError.message : "No fue posible cargar la recepción."); })
      .finally(() => { if (active) setIsLoading(false); });
    return () => { active = false; };
  }, [date, appliedSearch]);

  async function checkIn(appointment: ReceptionAppointment) {
    setIsSaving(true); setError("");
    try {
      await receptionCheckIn(appointment.id);
      setNotice(`${appointment.patientName} fue marcado como Presente.`);
      await load();
    } catch (actionError) {
      setError(actionError instanceof FinalReleaseApiError ? actionError.message : "No fue posible confirmar la llegada.");
    } finally { setIsSaving(false); }
  }

  async function confirmStatusAction() {
    if (!confirmAction) return;
    setIsSaving(true); setError("");
    try {
      if (confirmAction.type === "cancel") {
        await receptionCancel(confirmAction.appointment.id);
        setNotice("La cita fue cancelada sin eliminar su registro.");
      } else {
        await receptionNoShow(confirmAction.appointment.id);
        setNotice("La cita fue marcada como No asistió.");
      }
      setConfirmAction(null);
      await load();
    } catch (actionError) {
      setError(actionError instanceof FinalReleaseApiError ? actionError.message : "No fue posible actualizar la cita.");
    } finally { setIsSaving(false); }
  }

  async function openReschedule(appointment: ReceptionAppointment) {
    setRescheduling(appointment); setSpecialtyId(appointment.specialtyId); setDoctorId(appointment.doctorId);
    const appointmentDate = appointment.startsAt.slice(0, 10) < localDate() ? localDate() : appointment.startsAt.slice(0, 10);
    setNewDate(appointmentDate); setSlotId(""); setError("");
    try {
      const [specialtyItems, doctorItems, slotItems] = await Promise.all([
        getReceptionSpecialties(),
        getReceptionDoctors(appointment.specialtyId),
        getReceptionSlots(appointment.doctorId, appointmentDate),
      ]);
      setSpecialties(specialtyItems); setDoctors(doctorItems); setSlots(slotItems);
    } catch (loadError) {
      setError(loadError instanceof FinalReleaseApiError ? loadError.message : "No fue posible cargar horarios para reprogramar.");
    }
  }

  async function changeSpecialty(value: string) {
    setSpecialtyId(value); setDoctorId(""); setSlotId(""); setSlots([]);
    setDoctors(value ? await getReceptionDoctors(value) : []);
  }
  async function changeDoctor(value: string) {
    setDoctorId(value); setSlotId("");
    setSlots(value ? await getReceptionSlots(value, newDate) : []);
  }
  async function changeNewDate(value: string) {
    setNewDate(value); setSlotId("");
    setSlots(doctorId ? await getReceptionSlots(doctorId, value) : []);
  }

  async function submitReschedule(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    if (!rescheduling || !specialtyId || !doctorId || !slotId) return;
    setIsSaving(true); setError("");
    try {
      await receptionReschedule(rescheduling.id, { specialtyId, doctorId, availabilityId: slotId });
      setNotice("La cita fue reprogramada y la nueva hora quedó confirmada.");
      setRescheduling(null);
      await load();
    } catch (actionError) {
      setError(actionError instanceof FinalReleaseApiError ? actionError.message : "No fue posible reprogramar la cita.");
    } finally { setIsSaving(false); }
  }

  return (
    <AppointmentShell allowedRole="Recepcionista">
      {() => <div className={styles.page}>
        <header className={styles.pageHeader}>
          <div><p className={styles.eyebrow}>Recepción · HU-13</p><h1>Llegadas y citas del día</h1><p className={styles.description}>Busca pacientes o citas y ejecuta únicamente acciones administrativas. La información clínica permanece fuera de este espacio.</p></div>
          <div className={styles.metric}><strong>{appointments.length}</strong><span>citas visibles</span></div>
        </header>
        {notice ? <p className={styles.notice} role="status">{notice}</p> : null}
        {error && !rescheduling ? <p className={styles.error} role="alert">{error}</p> : null}
        <form className={styles.filters} onSubmit={(event) => { event.preventDefault(); setAppliedSearch(search); }}>
          <label className={styles.field}><span>Fecha</span><input id="reception-date" type="date" value={date} onChange={(event) => { setIsLoading(true); setDate(event.target.value); }} /></label>
          <label className={styles.field}><span>Paciente, correo, médico o cita</span><input id="reception-search" maxLength={100} value={search} onChange={(event) => setSearch(event.target.value)} placeholder="Buscar información administrativa" /></label>
          <button className={styles.primaryButton} type="submit">Buscar</button>
        </form>
        <section className={styles.cardGrid} aria-label="Citas de recepción">
          {isLoading ? <div className={styles.empty}>Cargando citas…</div> : appointments.length === 0 ? <div className={styles.empty}><strong>No hay citas para estos filtros.</strong><span>Selecciona otra fecha o cambia la búsqueda.</span></div> : appointments.map((appointment) => <article className={styles.card} key={appointment.id}>
            <div className={styles.cardTop}><div className={styles.identity}><strong>{appointment.patientName}</strong><span>{appointment.patientEmail}</span><span>{appointment.patientPhone || "Sin teléfono registrado"}</span></div><AppointmentStatusBadge status={appointment.status} /></div>
            <dl className={styles.details}><div><dt>Fecha</dt><dd>{formatDate(appointment.startsAt)}</dd></div><div><dt>Horario</dt><dd>{`${formatTime(appointment.startsAt)} – ${formatTime(appointment.endsAt)}`}</dd></div><div><dt>Médico</dt><dd>{appointment.doctorName}</dd></div><div><dt>Especialidad</dt><dd>{appointment.specialtyName}</dd></div></dl>
            {appointment.status === "Programada" ? <div className={styles.actions}>
              {date === localDate() ? <button className={styles.primaryButton} type="button" disabled={isSaving} onClick={() => void checkIn(appointment)}>Marcar Presente</button> : null}
              <button className={styles.secondaryButton} type="button" disabled={isSaving} onClick={() => void openReschedule(appointment)}>Reprogramar</button>
              {new Date(appointment.startsAt) <= new Date() ? <button className={styles.secondaryButton} type="button" disabled={isSaving} onClick={() => setConfirmAction({ type: "no-show", appointment })}>No asistió</button> : null}
              <button className={styles.dangerButton} type="button" disabled={isSaving} onClick={() => setConfirmAction({ type: "cancel", appointment })}>Cancelar</button>
            </div> : null}
          </article>)}
        </section>

        <Modal isOpen={Boolean(confirmAction)} title={confirmAction?.type === "cancel" ? "Confirmar cancelación" : "Confirmar inasistencia"} description="La cita conservará su registro y su nuevo estado." onClose={() => !isSaving && setConfirmAction(null)}>
          <div className={styles.modalForm}><p>{confirmAction?.appointment.patientName} · {confirmAction ? `${formatDate(confirmAction.appointment.startsAt)} ${formatTime(confirmAction.appointment.startsAt)}` : ""}</p><div className={styles.modalActions}><button className={styles.secondaryButton} type="button" onClick={() => setConfirmAction(null)} disabled={isSaving}>Volver</button><button className={confirmAction?.type === "cancel" ? styles.dangerButton : styles.primaryButton} type="button" onClick={() => void confirmStatusAction()} disabled={isSaving}>{isSaving ? "Procesando…" : "Confirmar"}</button></div></div>
        </Modal>

        <Modal isOpen={Boolean(rescheduling)} title="Reprogramar cita" description="Selecciona una especialidad, médico y horario realmente disponible." onClose={() => !isSaving && setRescheduling(null)}>
          <form className={styles.modalForm} onSubmit={submitReschedule}>
            {error ? <p className={styles.error} role="alert">{error}</p> : null}
            <label className={styles.field}><span>Especialidad</span><select id="reschedule-specialty" value={specialtyId} onChange={(event) => void changeSpecialty(event.target.value)} required><option value="">Seleccionar</option>{specialties.map((item) => <option key={item.id} value={item.id}>{item.name}</option>)}</select></label>
            <label className={styles.field}><span>Médico</span><select id="reschedule-doctor" value={doctorId} onChange={(event) => void changeDoctor(event.target.value)} required><option value="">Seleccionar</option>{doctors.map((item) => <option key={item.id} value={item.id}>{`${item.firstName} ${item.lastName}`}</option>)}</select></label>
            <label className={styles.field}><span>Fecha</span><input id="reschedule-date" type="date" min={localDate()} value={newDate} onChange={(event) => void changeNewDate(event.target.value)} required /></label>
            <label className={styles.field}><span>Horario disponible</span><select id="reschedule-slot" value={slotId} onChange={(event) => setSlotId(event.target.value)} required><option value="">Seleccionar</option>{slots.map((slot) => <option key={slot.id} value={slot.id}>{`${formatTime(slot.startsAt)} – ${formatTime(slot.endsAt)}`}</option>)}</select></label>
            <div className={styles.modalActions}><button className={styles.secondaryButton} type="button" onClick={() => setRescheduling(null)} disabled={isSaving}>Volver</button><button className={styles.primaryButton} type="submit" disabled={isSaving || !slotId}>{isSaving ? "Reprogramando…" : "Confirmar nueva hora"}</button></div>
          </form>
        </Modal>
      </div>}
    </AppointmentShell>
  );
}
