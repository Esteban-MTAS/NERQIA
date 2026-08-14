"use client";

import { useEffect, useState } from "react";
import { AppointmentShell } from "@/components/appointments/AppointmentShell";
import { FinalReleaseApiError, getOwnHistory } from "@/services/final-release-api";
import type { ClinicalHistoryItem } from "@/types/final-release";
import styles from "../finalization.module.css";

const formatDate = (value: string) => new Intl.DateTimeFormat("es-DO", { dateStyle: "long", timeStyle: "short" }).format(new Date(value));

export default function PatientHistoryPage() {
  const [history, setHistory] = useState<ClinicalHistoryItem[]>([]);
  const [isLoading, setIsLoading] = useState(true);
  const [error, setError] = useState("");

  useEffect(() => {
    let active = true;
    getOwnHistory()
      .then((items) => active && setHistory(items))
      .catch((loadError) => active && setError(loadError instanceof FinalReleaseApiError ? loadError.message : "No fue posible cargar tu historial."))
      .finally(() => active && setIsLoading(false));
    return () => { active = false; };
  }, []);

  return <AppointmentShell allowedRole="Paciente">{() => <div className={styles.page}>
    <header className={styles.pageHeader}><div><p className={styles.eyebrow}>Historial clínico · HU-09</p><h1>Tu información de salud</h1><p className={styles.description}>Consulta en modo de solo lectura los datos registrados en tus consultas completadas. Ningún paciente puede abrir el historial de otra persona.</p></div><div className={styles.metric}><strong>{history.length}</strong><span>consultas completadas</span></div></header>
    {error ? <p className={styles.error} role="alert">{error}</p> : null}
    <section className={styles.historyGrid} aria-label="Historial clínico propio">
      {isLoading ? <div className={styles.empty}>Cargando tu historial…</div> : history.length === 0 ? <div className={styles.empty}><strong>Aún no tienes consultas completadas.</strong><span>Las consultas finalizadas aparecerán aquí en modo de solo lectura.</span></div> : history.map((item) => <article className={styles.historyCard} key={item.consultationId}>
        <div className={styles.historyHeader}><div className={styles.identity}><strong>{item.specialtyName}</strong><span>{item.doctorName}</span></div><time dateTime={item.completedAt}>{formatDate(item.completedAt)}</time></div>
        <div className={styles.clinicalBlock}><h3>Diagnóstico</h3><p>{item.diagnosis}</p></div>
        <div className={styles.clinicalBlock}><h3>Observaciones</h3><p>{item.observations}</p></div>
        <div className={styles.clinicalBlock}><h3>Indicaciones</h3><p>{item.instructions}</p></div>
      </article>)}
    </section>
  </div>}</AppointmentShell>;
}
