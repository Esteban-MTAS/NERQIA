"use client";

import { useEffect, useMemo, useState, type FormEvent } from "react";
import { AppointmentShell } from "@/components/appointments/AppointmentShell";
import {
  FinalReleaseApiError,
  getReceptionAppointments,
  getReceptionArsPlans,
  getReceptionArsProviders,
  getReceptionPatientInsurance,
  saveReceptionPatientInsurance,
} from "@/services/final-release-api";
import type {
  ArsPlan,
  ArsProvider,
  PatientInsurance,
  ReceptionAppointment,
} from "@/types/final-release";
import styles from "../../finalization.module.css";

const localDate = () => {
  const value = new Date();
  value.setMinutes(value.getMinutes() - value.getTimezoneOffset());
  return value.toISOString().slice(0, 10);
};

const formatDateTime = (value: string) =>
  new Intl.DateTimeFormat("es-DO", {
    dateStyle: "medium",
    timeStyle: "short",
  }).format(new Date(value));

export default function ReceptionInsurancePage() {
  const [date, setDate] = useState(localDate());
  const [search, setSearch] = useState("");
  const [appointments, setAppointments] = useState<ReceptionAppointment[]>([]);
  const [providers, setProviders] = useState<ArsProvider[]>([]);
  const [plans, setPlans] = useState<ArsPlan[]>([]);
  const [selectedAppointment, setSelectedAppointment] = useState<ReceptionAppointment | null>(null);
  const [currentInsurance, setCurrentInsurance] = useState<PatientInsurance | null>(null);
  const [providerId, setProviderId] = useState("");
  const [planId, setPlanId] = useState("");
  const [affiliateNumber, setAffiliateNumber] = useState("");
  const [membershipStatus, setMembershipStatus] = useState("Activa");
  const [authorizationStatus, setAuthorizationStatus] = useState("NoRequerida");
  const [isLoading, setIsLoading] = useState(true);
  const [isSaving, setIsSaving] = useState(false);
  const [notice, setNotice] = useState("");
  const [error, setError] = useState("");

  async function loadAppointments(targetDate = date, targetSearch = search) {
    setIsLoading(true);
    setError("");
    try {
      setAppointments(await getReceptionAppointments(targetDate, targetSearch));
    } catch (loadError) {
      setError(
        loadError instanceof FinalReleaseApiError
          ? loadError.message
          : "No fue posible cargar las citas.",
      );
    } finally {
      setIsLoading(false);
    }
  }

  useEffect(() => {
    let active = true;

    Promise.all([
      getReceptionAppointments(localDate(), ""),
      getReceptionArsProviders(),
      getReceptionArsPlans(),
    ])
      .then(([appointmentItems, providerItems, planItems]) => {
        if (!active) return;
        setAppointments(appointmentItems);
        setProviders(providerItems);
        setPlans(planItems);
      })
      .catch((loadError) => {
        if (!active) return;
        setError(
          loadError instanceof FinalReleaseApiError
            ? loadError.message
            : "No fue posible cargar el mÃ³dulo de ARS.",
        );
      })
      .finally(() => {
        if (active) setIsLoading(false);
      });

    return () => {
      active = false;
    };
  }, []);

  const filteredPlans = useMemo(
    () => plans.filter((plan) => plan.arsProviderId === providerId && plan.isActive),
    [plans, providerId],
  );

  async function selectPatient(appointment: ReceptionAppointment) {
    setSelectedAppointment(appointment);
    setNotice("");
    setError("");
    setProviderId("");
    setPlanId("");
    setAffiliateNumber("");
    setMembershipStatus("Activa");
    setAuthorizationStatus("NoRequerida");

    try {
      const insurance = await getReceptionPatientInsurance(appointment.patientUserId);
      setCurrentInsurance(insurance);

      if (!insurance) return;

      const provider = providers.find((item) => item.name === insurance.arsName);
      const plan = plans.find(
        (item) =>
          item.arsProviderId === provider?.id &&
          item.name === insurance.planName,
      );

      setProviderId(provider?.id ?? "");
      setPlanId(plan?.id ?? "");
      setAffiliateNumber(insurance.affiliateNumber);
      setMembershipStatus(insurance.membershipStatus);
      setAuthorizationStatus(insurance.authorizationStatus);
    } catch (loadError) {
      setError(
        loadError instanceof FinalReleaseApiError
          ? loadError.message
          : "No fue posible consultar la ARS del paciente.",
      );
    }
  }

  function changeProvider(value: string) {
    setProviderId(value);
    setPlanId("");
  }

  async function saveInsurance(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    if (!selectedAppointment || !planId) return;

    setIsSaving(true);
    setNotice("");
    setError("");

    try {
      const saved = await saveReceptionPatientInsurance(
        selectedAppointment.patientUserId,
        {
          arsPlanId: planId,
          affiliateNumber: affiliateNumber.trim(),
          membershipStatus,
          authorizationStatus,
        },
      );

      setCurrentInsurance(saved);
      setNotice(
        `La ARS de ${selectedAppointment.patientName} fue guardada correctamente.`,
      );
    } catch (saveError) {
      setError(
        saveError instanceof FinalReleaseApiError
          ? saveError.message
          : "No fue posible guardar la ARS del paciente.",
      );
    } finally {
      setIsSaving(false);
    }
  }

  return (
    <AppointmentShell allowedRole="Recepcionista">
      {() => (
        <div className={styles.page}>
          <header className={styles.pageHeader}>
            <div>
              <p className={styles.eyebrow}>RecepciÃ³n Â· ARS</p>
              <h1>ARS del paciente</h1>
              <p className={styles.description}>
                Busca al paciente mediante su cita y registra o actualiza su ARS y plan.
                Este espacio no permite crear ni modificar el catÃ¡logo de ARS.
              </p>
            </div>
          </header>

          {notice ? <p className={styles.notice} role="status">{notice}</p> : null}
          {error ? <p className={styles.error} role="alert">{error}</p> : null}

          <form
            className={styles.filters}
            onSubmit={(event) => {
              event.preventDefault();
              void loadAppointments();
            }}
          >
            <label className={styles.field}>
              <span>Fecha de la cita</span>
              <input
                type="date"
                value={date}
                onChange={(event) => {
                  const value = event.target.value;
                  setDate(value);
                  void loadAppointments(value, search);
                }}
              />
            </label>
            <label className={styles.field}>
              <span>Paciente, correo, mÃ©dico o cita</span>
              <input
                value={search}
                maxLength={100}
                onChange={(event) => setSearch(event.target.value)}
                placeholder="Buscar paciente por su cita"
              />
            </label>
            <button className={styles.primaryButton} type="submit">
              Buscar
            </button>
          </form>

          <section className={styles.cardGrid} aria-label="Pacientes encontrados por cita">
            {isLoading ? (
              <div className={styles.empty}>Cargando citasâ€¦</div>
            ) : appointments.length === 0 ? (
              <div className={styles.empty}>
                <strong>No hay citas para esos filtros.</strong>
                <span>Cambia la fecha o el tÃ©rmino de bÃºsqueda.</span>
              </div>
            ) : (
              appointments.map((appointment) => (
                <article className={styles.card} key={appointment.id}>
                  <div className={styles.identity}>
                    <strong>{appointment.patientName}</strong>
                    <span>{appointment.patientEmail}</span>
                    <span>{appointment.patientPhone || "Sin telÃ©fono registrado"}</span>
                  </div>
                  <dl className={styles.details}>
                    <div><dt>Cita</dt><dd>{formatDateTime(appointment.startsAt)}</dd></div>
                    <div><dt>MÃ©dico</dt><dd>{appointment.doctorName}</dd></div>
                    <div><dt>Especialidad</dt><dd>{appointment.specialtyName}</dd></div>
                  </dl>
                  <div className={styles.actions}>
                    <button
                      className={styles.primaryButton}
                      type="button"
                      onClick={() => void selectPatient(appointment)}
                    >
                      {selectedAppointment?.id === appointment.id
                        ? "Paciente seleccionado"
                        : "Gestionar ARS"}
                    </button>
                  </div>
                </article>
              ))
            )}
          </section>

          {selectedAppointment ? (
            <section className={styles.section} aria-label="Formulario de ARS del paciente">
              <div className={styles.sectionHeader}>
                <div>
                  <h2>{selectedAppointment.patientName}</h2>
                  <p className={styles.muted}>
                    {currentInsurance
                      ? `Actual: ${currentInsurance.arsName} Â· ${currentInsurance.planName}`
                      : "Este paciente no tiene una ARS registrada."}
                  </p>
                </div>
              </div>

              <form className={styles.modalForm} onSubmit={saveInsurance}>
                <div className={styles.formGrid}>
                  <label className={styles.field}>
                    <span>ARS</span>
                    <select
                      value={providerId}
                      onChange={(event) => changeProvider(event.target.value)}
                      required
                    >
                      <option value="">Seleccionar ARS</option>
                      {providers
                        .filter((provider) => provider.isActive)
                        .map((provider) => (
                          <option key={provider.id} value={provider.id}>
                            {provider.name}
                          </option>
                        ))}
                    </select>
                  </label>

                  <label className={styles.field}>
                    <span>Plan</span>
                    <select
                      value={planId}
                      onChange={(event) => setPlanId(event.target.value)}
                      disabled={!providerId}
                      required
                    >
                      <option value="">Seleccionar plan</option>
                      {filteredPlans.map((plan) => (
                        <option key={plan.id} value={plan.id}>
                          {plan.name}
                        </option>
                      ))}
                    </select>
                  </label>

                  <label className={styles.field}>
                    <span>NÃºmero de afiliado</span>
                    <input
                      value={affiliateNumber}
                      maxLength={80}
                      onChange={(event) => setAffiliateNumber(event.target.value)}
                      placeholder="NÃºmero o cÃ³digo del carnet"
                      required
                    />
                  </label>

                  <label className={styles.field}>
                    <span>Estado de afiliaciÃ³n</span>
                    <select
                      value={membershipStatus}
                      onChange={(event) => setMembershipStatus(event.target.value)}
                    >
                      <option value="Activa">Activa</option>
                      <option value="Inactiva">Inactiva</option>
                    </select>
                  </label>

                  <label className={styles.field}>
                    <span>AutorizaciÃ³n</span>
                    <select
                      value={authorizationStatus}
                      onChange={(event) => setAuthorizationStatus(event.target.value)}
                    >
                      <option value="NoRequerida">No requerida</option>
                      <option value="Pendiente">Pendiente</option>
                      <option value="Autorizada">Autorizada</option>
                      <option value="Rechazada">Rechazada</option>
                    </select>
                  </label>
                </div>

                <div className={styles.modalActions}>
                  <button
                    className={styles.primaryButton}
                    type="submit"
                    disabled={isSaving || !providerId || !planId || !affiliateNumber.trim()}
                  >
                    {isSaving ? "Guardandoâ€¦" : currentInsurance ? "Actualizar ARS" : "Asignar ARS"}
                  </button>
                </div>
              </form>
            </section>
          ) : null}
        </div>
      )}
    </AppointmentShell>
  );
}
