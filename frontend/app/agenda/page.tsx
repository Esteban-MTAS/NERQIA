"use client";

import { useCallback, useEffect, useState, type FormEvent } from "react";
import { AppointmentShell } from "@/components/appointments/AppointmentShell";
import { AppointmentStatusBadge } from "@/components/appointments/AppointmentStatusBadge";
import { Modal } from "@/components/ui/Modal";
import {
  AppointmentApiError,
  createDoctorAvailability,
  getDoctorAgenda,
  getDoctorAvailability,
} from "@/services/appointment-api";
import {
  completeConsultation,
  FinalReleaseApiError,
  getDoctorPatientHistory,
  startConsultation,
} from "@/services/final-release-api";
import type { Appointment, AvailabilitySlot } from "@/types/appointments";
import type { ClinicalHistoryItem } from "@/types/final-release";
import styles from "../citas/appointments.module.css";

const localDate = () => {
  const value = new Date();
  value.setMinutes(value.getMinutes() - value.getTimezoneOffset());
  return value.toISOString().slice(0, 10);
};

const formatDate = (value: string) =>
  new Intl.DateTimeFormat("es-DO", {
    weekday: "short",
    day: "numeric",
    month: "short",
    year: "numeric",
  }).format(new Date(value));

const formatTime = (value: string) =>
  new Intl.DateTimeFormat("es-DO", { hour: "numeric", minute: "2-digit" }).format(
    new Date(value),
  );

export default function DoctorAgendaPage() {
  const [date, setDate] = useState(localDate());
  const [appointments, setAppointments] = useState<Appointment[]>([]);
  const [availability, setAvailability] = useState<AvailabilitySlot[]>([]);
  const [startsAt, setStartsAt] = useState(`${localDate()}T09:00`);
  const [endsAt, setEndsAt] = useState(`${localDate()}T09:30`);
  const [isLoading, setIsLoading] = useState(true);
  const [isSaving, setIsSaving] = useState(false);
  const [notice, setNotice] = useState("");
  const [error, setError] = useState("");
  const [consultationAppointment, setConsultationAppointment] = useState<Appointment | null>(null);
  const [historyAppointment, setHistoryAppointment] = useState<Appointment | null>(null);
  const [patientHistory, setPatientHistory] = useState<ClinicalHistoryItem[]>([]);
  const [clinicalForm, setClinicalForm] = useState({ diagnosis: "", observations: "", instructions: "" });

  const loadAgenda = useCallback(async () => {
    const [agendaItems, availabilityItems] = await Promise.all([
      getDoctorAgenda(date),
      getDoctorAvailability(date),
    ]);
    setAppointments(agendaItems);
    setAvailability(availabilityItems);
  }, [date]);

  useEffect(() => {
    let active = true;
    Promise.all([getDoctorAgenda(date), getDoctorAvailability(date)])
      .then(([agendaItems, availabilityItems]) => {
        if (!active) return;
        setAppointments(agendaItems);
        setAvailability(availabilityItems);
      })
      .catch((loadError) => {
        if (active) {
          setError(
            loadError instanceof AppointmentApiError
              ? loadError.message
              : "No fue posible cargar tu agenda.",
          );
        }
      })
      .finally(() => active && setIsLoading(false));
    return () => {
      active = false;
    };
  }, [date]);

  function handleDateChange(nextDate: string) {
    setIsLoading(true);
    setDate(nextDate);
    setStartsAt(`${nextDate}T09:00`);
    setEndsAt(`${nextDate}T09:30`);
  }

  async function handleAvailability(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    setIsSaving(true);
    setError("");
    setNotice("");
    try {
      await createDoctorAvailability({
        startsAt: new Date(startsAt).toISOString(),
        endsAt: new Date(endsAt).toISOString(),
      });
      setNotice("Horario publicado correctamente y disponible para reservas.");
      await loadAgenda();
    } catch (saveError) {
      setError(
        saveError instanceof AppointmentApiError
          ? saveError.message
          : "No fue posible publicar el horario.",
      );
    } finally {
      setIsSaving(false);
    }
  }

  async function handleStartConsultation(appointment: Appointment) {
    setIsSaving(true); setError(""); setNotice("");
    try {
      await startConsultation(appointment.id);
      setNotice(`La consulta de ${appointment.patientName} está en curso.`);
      await loadAgenda();
    } catch (actionError) {
      setError(actionError instanceof FinalReleaseApiError ? actionError.message : "No fue posible iniciar la consulta.");
    } finally { setIsSaving(false); }
  }

  async function handleCompleteConsultation(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    if (!consultationAppointment) return;
    setIsSaving(true); setError(""); setNotice("");
    try {
      await completeConsultation(consultationAppointment.id, clinicalForm);
      setNotice("La consulta fue completada y quedó disponible en el historial autorizado.");
      setConsultationAppointment(null);
      setClinicalForm({ diagnosis: "", observations: "", instructions: "" });
      await loadAgenda();
    } catch (actionError) {
      setError(actionError instanceof FinalReleaseApiError ? actionError.message : "No fue posible completar la consulta.");
    } finally { setIsSaving(false); }
  }

  async function openPatientHistory(appointment: Appointment) {
    setHistoryAppointment(appointment); setError("");
    try {
      setPatientHistory(await getDoctorPatientHistory(appointment.patientUserId));
    } catch (loadError) {
      setError(loadError instanceof FinalReleaseApiError ? loadError.message : "No fue posible cargar el historial autorizado.");
      setHistoryAppointment(null);
    }
  }

  return (
    <AppointmentShell allowedRole="Medico">
      {() => (
        <div className={styles.page}>
          <header className={styles.pageHeader}>
            <div>
              <p className={styles.eyebrow}>Agenda médica</p>
              <h1>Tu jornada, con claridad</h1>
              <p>Consulta únicamente tus citas, filtra la fecha y publica espacios disponibles.</p>
            </div>
            <div className={styles.headerMetric}>
              <strong>{appointments.length}</strong>
              <span>citas en la fecha</span>
            </div>
          </header>

          {notice ? <div className={styles.notice} role="status">{notice}</div> : null}
          {error ? <div className={styles.errorNotice} role="alert">{error}</div> : null}

          <section className={styles.bookingCard} aria-labelledby="availability-title">
            <div className={styles.sectionHeading}>
              <div>
                <span className={styles.step}>01</span>
                <h2 id="availability-title">Publicar disponibilidad</h2>
              </div>
              <p>Los horarios solapados, duplicados o pasados se rechazan antes de publicarse.</p>
            </div>
            <form className={styles.availabilityForm} onSubmit={handleAvailability}>
              <label className={styles.field}>
                <span>Fecha de agenda</span>
                <input
                  type="date"
                  min={localDate()}
                  value={date}
                  onChange={(event) => handleDateChange(event.target.value)}
                />
              </label>
              <label className={styles.field}>
                <span>Inicio</span>
                <input
                  type="datetime-local"
                  min={`${localDate()}T00:00`}
                  value={startsAt}
                  onChange={(event) => setStartsAt(event.target.value)}
                  required
                />
              </label>
              <label className={styles.field}>
                <span>Fin</span>
                <input
                  type="datetime-local"
                  min={startsAt}
                  value={endsAt}
                  onChange={(event) => setEndsAt(event.target.value)}
                  required
                />
              </label>
              <button className={styles.primaryButton} type="submit" disabled={isSaving}>
                {isSaving ? "Publicando…" : "Publicar horario"}
              </button>
            </form>
            <div className={styles.availabilityList} aria-label="Disponibilidad publicada">
              {availability.length === 0 ? (
                <p className={styles.helper}>No hay horarios publicados para esta fecha.</p>
              ) : availability.map((slot) => (
                <span className={styles.availabilityItem} key={slot.id}>
                  {`${formatTime(slot.startsAt)} – ${formatTime(slot.endsAt)}`}
                </span>
              ))}
            </div>
          </section>

          <section className={styles.appointmentsSection} aria-labelledby="agenda-title">
            <div className={styles.sectionHeading}>
              <div>
                <span className={styles.step}>02</span>
                <h2 id="agenda-title">Agenda del día</h2>
              </div>
              <label className={styles.field}>
                <span>Filtrar por fecha</span>
                <input type="date" value={date} onChange={(event) => handleDateChange(event.target.value)} />
              </label>
            </div>

            {isLoading ? (
              <div className={styles.emptyState}>Cargando tu agenda…</div>
            ) : appointments.length === 0 ? (
              <div className={styles.emptyState}>
                <strong>No tienes citas para esta fecha.</strong>
                <span>Los horarios publicados seguirán visibles para los pacientes.</span>
              </div>
            ) : (
              <div className={styles.appointmentGrid}>
                {appointments.map((appointment) => (
                  <article className={styles.appointmentCard} key={appointment.id}>
                    <div className={styles.cardTop}>
                      <div className={styles.dateTile}>
                        <strong>{formatTime(appointment.startsAt)}</strong>
                        <span>hora</span>
                      </div>
                      <AppointmentStatusBadge status={appointment.status} />
                    </div>
                    <div className={styles.cardBody}>
                      <p>{appointment.specialtyName}</p>
                      <h3>{appointment.patientName}</h3>
                      <dl>
                        <div><dt>Fecha</dt><dd>{formatDate(appointment.startsAt)}</dd></div>
                        <div><dt>Horario</dt><dd>{`${formatTime(appointment.startsAt)} – ${formatTime(appointment.endsAt)}`}</dd></div>
                        <div><dt>Estado</dt><dd>{appointment.status}</dd></div>
                      </dl>
                    </div>
                    {appointment.status === "Presente" || appointment.status === "En consulta" || appointment.status === "Completada" ? (
                      <div className={styles.modalActions}>
                        {appointment.status === "Presente" ? <button className={styles.primaryButton} type="button" disabled={isSaving} onClick={() => void handleStartConsultation(appointment)}>Iniciar consulta</button> : null}
                        {appointment.status === "En consulta" ? <button className={styles.primaryButton} type="button" disabled={isSaving} onClick={() => setConsultationAppointment(appointment)}>Completar consulta</button> : null}
                        <button type="button" disabled={isSaving} onClick={() => void openPatientHistory(appointment)}>Ver historial</button>
                      </div>
                    ) : null}
                  </article>
                ))}
              </div>
            )}
          </section>
          <Modal isOpen={Boolean(consultationAppointment)} title="Completar consulta" description={`Registra diagnóstico, observaciones e indicaciones para ${consultationAppointment?.patientName ?? "el paciente"}.`} onClose={() => !isSaving && setConsultationAppointment(null)}>
            <form className={styles.cancelConfirmation} onSubmit={handleCompleteConsultation}>
              <label className={styles.field}><span>Diagnóstico</span><textarea id="diagnosis" maxLength={2000} value={clinicalForm.diagnosis} onChange={(event) => setClinicalForm({ ...clinicalForm, diagnosis: event.target.value })} required /></label>
              <label className={styles.field}><span>Observaciones</span><textarea id="observations" maxLength={4000} value={clinicalForm.observations} onChange={(event) => setClinicalForm({ ...clinicalForm, observations: event.target.value })} required /></label>
              <label className={styles.field}><span>Indicaciones</span><textarea id="instructions" maxLength={4000} value={clinicalForm.instructions} onChange={(event) => setClinicalForm({ ...clinicalForm, instructions: event.target.value })} required /></label>
              <div className={styles.modalActions}><button type="button" onClick={() => setConsultationAppointment(null)} disabled={isSaving}>Volver</button><button className={styles.primaryButton} type="submit" disabled={isSaving}>{isSaving ? "Guardando…" : "Completar consulta"}</button></div>
            </form>
          </Modal>
          <Modal isOpen={Boolean(historyAppointment)} title={`Historial de ${historyAppointment?.patientName ?? "paciente"}`} description="Visible porque existe una relación asistencial autorizada." onClose={() => setHistoryAppointment(null)}>
            <div className={styles.cancelConfirmation}>
              {patientHistory.length === 0 ? <p>No existen consultas completadas para mostrar.</p> : patientHistory.map((item) => <article key={item.consultationId}><strong>{item.specialtyName}</strong><p>{item.diagnosis}</p><small>{formatDate(item.completedAt)}</small></article>)}
              <div className={styles.modalActions}><button type="button" onClick={() => setHistoryAppointment(null)}>Cerrar</button></div>
            </div>
          </Modal>
        </div>
      )}
    </AppointmentShell>
  );
}
