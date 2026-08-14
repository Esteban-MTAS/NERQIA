"use client";

import { useCallback, useEffect, useMemo, useState } from "react";
import { AppointmentShell } from "@/components/appointments/AppointmentShell";
import { AppointmentStatusBadge } from "@/components/appointments/AppointmentStatusBadge";
import { Modal } from "@/components/ui/Modal";
import {
  AppointmentApiError,
  bookAppointment,
  cancelAppointment,
  getAvailableSlots,
  getBookingDoctors,
  getBookingSpecialties,
  getPatientAppointments,
} from "@/services/appointment-api";
import type {
  Appointment,
  AvailabilitySlot,
  BookingDoctor,
  BookingSpecialty,
} from "@/types/appointments";
import styles from "./appointments.module.css";

const today = () => {
  const date = new Date();
  date.setMinutes(date.getMinutes() - date.getTimezoneOffset());
  return date.toISOString().slice(0, 10);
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

export default function PatientAppointmentsPage() {
  const [specialties, setSpecialties] = useState<BookingSpecialty[]>([]);
  const [doctors, setDoctors] = useState<BookingDoctor[]>([]);
  const [slots, setSlots] = useState<AvailabilitySlot[]>([]);
  const [appointments, setAppointments] = useState<Appointment[]>([]);
  const [specialtyId, setSpecialtyId] = useState("");
  const [doctorId, setDoctorId] = useState("");
  const [date, setDate] = useState(today());
  const [slotId, setSlotId] = useState("");
  const [cancelTarget, setCancelTarget] = useState<Appointment | null>(null);
  const [isLoading, setIsLoading] = useState(true);
  const [isLoadingSlots, setIsLoadingSlots] = useState(false);
  const [isSaving, setIsSaving] = useState(false);
  const [notice, setNotice] = useState("");
  const [error, setError] = useState("");

  const loadAppointments = useCallback(async () => {
    setAppointments(await getPatientAppointments());
  }, []);

  useEffect(() => {
    let active = true;
    Promise.all([getBookingSpecialties(), getPatientAppointments()])
      .then(([specialtyItems, appointmentItems]) => {
        if (!active) return;
        setSpecialties(specialtyItems);
        setAppointments(appointmentItems);
      })
      .catch((loadError) => {
        if (active) {
          setError(
            loadError instanceof AppointmentApiError
              ? loadError.message
              : "No fue posible cargar tus citas.",
          );
        }
      })
      .finally(() => active && setIsLoading(false));
    return () => {
      active = false;
    };
  }, []);

  useEffect(() => {
    if (!specialtyId) {
      return;
    }
    let active = true;
    getBookingDoctors(specialtyId)
      .then((items) => active && setDoctors(items))
      .catch((loadError) => {
        if (active) {
          setError(
            loadError instanceof AppointmentApiError
              ? loadError.message
              : "No fue posible cargar los médicos.",
          );
        }
      });
    return () => {
      active = false;
    };
  }, [specialtyId]);

  const loadSlots = useCallback(async () => {
    if (!doctorId || !date) {
      setSlots([]);
      return;
    }
    setIsLoadingSlots(true);
    try {
      setSlots(await getAvailableSlots(doctorId, date));
    } catch (loadError) {
      setError(
        loadError instanceof AppointmentApiError
          ? loadError.message
          : "No fue posible cargar los horarios.",
      );
    } finally {
      setIsLoadingSlots(false);
    }
  }, [date, doctorId]);

  useEffect(() => {
    if (!doctorId || !date) return;
    let active = true;
    getAvailableSlots(doctorId, date)
      .then((items) => active && setSlots(items))
      .catch((loadError) => {
        if (active) {
          setError(
            loadError instanceof AppointmentApiError
              ? loadError.message
              : "No fue posible cargar los horarios.",
          );
        }
      })
      .finally(() => active && setIsLoadingSlots(false));
    return () => {
      active = false;
    };
  }, [date, doctorId]);

  const selectedDoctor = useMemo(
    () => doctors.find((doctor) => doctor.id === doctorId),
    [doctorId, doctors],
  );

  async function handleBooking() {
    if (!specialtyId || !doctorId || !slotId) {
      setError("Selecciona especialidad, médico, fecha y horario antes de reservar.");
      return;
    }
    setIsSaving(true);
    setError("");
    setNotice("");
    try {
      const appointment = await bookAppointment({ specialtyId, doctorId, availabilityId: slotId });
      setNotice(
        `Cita reservada correctamente con ${appointment.doctorName} para ${formatDate(appointment.startsAt)} a las ${formatTime(appointment.startsAt)}.`,
      );
      setSlotId("");
      await Promise.all([loadAppointments(), loadSlots()]);
    } catch (saveError) {
      setError(
        saveError instanceof AppointmentApiError
          ? saveError.message
          : "No fue posible reservar la cita.",
      );
      await loadSlots();
    } finally {
      setIsSaving(false);
    }
  }

  async function confirmCancellation() {
    if (!cancelTarget) return;
    setIsSaving(true);
    setError("");
    try {
      await cancelAppointment(cancelTarget.id);
      setNotice("Cita cancelada correctamente. El horario volvió a estar disponible.");
      setCancelTarget(null);
      await Promise.all([loadAppointments(), loadSlots()]);
    } catch (cancelError) {
      setError(
        cancelError instanceof AppointmentApiError
          ? cancelError.message
          : "No fue posible cancelar la cita.",
      );
    } finally {
      setIsSaving(false);
    }
  }

  return (
    <AppointmentShell allowedRole="Paciente">
      {() => (
        <div className={styles.page}>
          <header className={styles.pageHeader}>
            <div>
              <p className={styles.eyebrow}>Gestión de citas</p>
              <h1>Encuentra tu próximo horario</h1>
              <p>Elige la especialidad, el profesional y un espacio realmente disponible.</p>
            </div>
            <div className={styles.headerMetric}>
              <strong>{appointments.filter((item) => item.status === "Programada").length}</strong>
              <span>citas programadas</span>
            </div>
          </header>

          {notice ? <div className={styles.notice} role="status">{notice}</div> : null}
          {error ? <div className={styles.errorNotice} role="alert">{error}</div> : null}

          <section className={styles.bookingCard} aria-labelledby="booking-title">
            <div className={styles.sectionHeading}>
              <div>
                <span className={styles.step}>01</span>
                <h2 id="booking-title">Reserva una cita</h2>
              </div>
              <p>Solo verás médicos activos y horarios sin otra reserva programada.</p>
            </div>

            <div className={styles.bookingGrid}>
              <label className={styles.field}>
                <span>Especialidad</span>
                <select
                  value={specialtyId}
                  onChange={(event) => {
                    setSpecialtyId(event.target.value);
                    setDoctorId("");
                    setSlotId("");
                    setSlots([]);
                  }}
                >
                  <option value="">Selecciona una especialidad</option>
                  {specialties.map((specialty) => (
                    <option key={specialty.id} value={specialty.id}>{specialty.name}</option>
                  ))}
                </select>
              </label>
              <label className={styles.field}>
                <span>Fecha</span>
                <input
                  type="date"
                  min={today()}
                  value={date}
                  onChange={(event) => {
                    setDate(event.target.value);
                    setSlotId("");
                    setSlots([]);
                    if (doctorId) setIsLoadingSlots(true);
                  }}
                />
              </label>
            </div>

            <div className={styles.selectionBlock}>
              <h3>Médico</h3>
              {!specialtyId ? (
                <p className={styles.helper}>Selecciona una especialidad para ver profesionales.</p>
              ) : doctors.length === 0 ? (
                <p className={styles.helper}>No hay médicos activos para esta especialidad.</p>
              ) : (
                <div className={styles.doctorGrid}>
                  {doctors.map((doctor) => (
                    <button
                      key={doctor.id}
                      type="button"
                      className={doctorId === doctor.id ? styles.selectedDoctor : styles.doctorCard}
                      onClick={() => {
                        setDoctorId(doctor.id);
                        setSlotId("");
                        setSlots([]);
                        setIsLoadingSlots(true);
                      }}
                      aria-pressed={doctorId === doctor.id}
                    >
                      <span className={styles.avatar} aria-hidden="true">
                        {doctor.firstName[0]}{doctor.lastName[0]}
                      </span>
                      <span>
                        <strong>{`${doctor.firstName} ${doctor.lastName}`}</strong>
                        <small>{doctor.specialties.map((item) => item.name).join(" · ")}</small>
                      </span>
                    </button>
                  ))}
                </div>
              )}
            </div>

            <div className={styles.selectionBlock}>
              <h3>Horarios disponibles</h3>
              {!doctorId ? (
                <p className={styles.helper}>Selecciona un médico para consultar su disponibilidad.</p>
              ) : isLoadingSlots ? (
                <p className={styles.helper}>Consultando horarios…</p>
              ) : slots.length === 0 ? (
                <div className={styles.emptyInline}>
                  <strong>Sin horarios libres para esta fecha</strong>
                  <span>Prueba con otro día o profesional.</span>
                </div>
              ) : (
                <div className={styles.slotGrid}>
                  {slots.map((slot) => (
                    <button
                      key={slot.id}
                      type="button"
                      className={slotId === slot.id ? styles.selectedSlot : styles.slot}
                      onClick={() => setSlotId(slot.id)}
                      aria-pressed={slotId === slot.id}
                    >
                      {formatTime(slot.startsAt)}
                    </button>
                  ))}
                </div>
              )}
            </div>

            <div className={styles.bookingSummary}>
              <div>
                <span>Tu selección</span>
                <strong>
                  {selectedDoctor
                    ? `${selectedDoctor.firstName} ${selectedDoctor.lastName} · ${date}`
                    : "Completa los pasos para reservar"}
                </strong>
              </div>
              <button type="button" onClick={handleBooking} disabled={!slotId || isSaving}>
                {isSaving ? "Reservando…" : "Confirmar reserva"}
              </button>
            </div>
          </section>

          <section className={styles.appointmentsSection} aria-labelledby="appointments-title">
            <div className={styles.sectionHeading}>
              <div>
                <span className={styles.step}>02</span>
                <h2 id="appointments-title">Tus citas</h2>
              </div>
              <p>Consulta el estado de cada cita sin perder el historial.</p>
            </div>

            {isLoading ? (
              <div className={styles.emptyState}>Cargando tus citas…</div>
            ) : appointments.length === 0 ? (
              <div className={styles.emptyState}>
                <strong>Aún no tienes citas registradas.</strong>
                <span>Utiliza el selector superior para reservar la primera.</span>
              </div>
            ) : (
              <div className={styles.appointmentGrid}>
                {appointments.map((appointment) => (
                  <article className={styles.appointmentCard} key={appointment.id}>
                    <div className={styles.cardTop}>
                      <div className={styles.dateTile}>
                        <strong>{new Date(appointment.startsAt).getDate()}</strong>
                        <span>{new Intl.DateTimeFormat("es-DO", { month: "short" }).format(new Date(appointment.startsAt))}</span>
                      </div>
                      <AppointmentStatusBadge status={appointment.status} />
                    </div>
                    <div className={styles.cardBody}>
                      <p>{appointment.specialtyName}</p>
                      <h3>{appointment.doctorName}</h3>
                      <dl>
                        <div><dt>Fecha</dt><dd>{formatDate(appointment.startsAt)}</dd></div>
                        <div><dt>Hora</dt><dd>{formatTime(appointment.startsAt)}</dd></div>
                      </dl>
                    </div>
                    {appointment.status === "Programada" ? (
                      <button
                        className={styles.cancelButton}
                        type="button"
                        onClick={() => setCancelTarget(appointment)}
                      >
                        Cancelar cita
                      </button>
                    ) : null}
                  </article>
                ))}
              </div>
            )}
          </section>

          <Modal
            isOpen={cancelTarget !== null}
            title="¿Cancelar esta cita?"
            description="La cita se conservará en tu historial y el horario quedará disponible para otra reserva."
            onClose={() => !isSaving && setCancelTarget(null)}
          >
            {cancelTarget ? (
              <div className={styles.cancelConfirmation}>
                <div>
                  <span>Médico</span>
                  <strong>{cancelTarget.doctorName}</strong>
                </div>
                <div>
                  <span>Fecha y hora</span>
                  <strong>{`${formatDate(cancelTarget.startsAt)} · ${formatTime(cancelTarget.startsAt)}`}</strong>
                </div>
                <div className={styles.modalActions}>
                  <button type="button" onClick={() => setCancelTarget(null)} disabled={isSaving}>
                    Volver
                  </button>
                  <button type="button" onClick={confirmCancellation} disabled={isSaving}>
                    {isSaving ? "Cancelando…" : "Cancelar cita"}
                  </button>
                </div>
              </div>
            ) : null}
          </Modal>
        </div>
      )}
    </AppointmentShell>
  );
}
