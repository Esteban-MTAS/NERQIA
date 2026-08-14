"use client";

import { useEffect, useState } from "react";
import { AppointmentShell } from "@/components/appointments/AppointmentShell";
import { FinalReleaseApiError, getOwnInsurance } from "@/services/final-release-api";
import type { PatientInsurance } from "@/types/final-release";
import styles from "../finalization.module.css";

const money = (value: number) => new Intl.NumberFormat("es-DO", { style: "currency", currency: "DOP" }).format(value);

export default function PatientInsurancePage() {
  const [insurance, setInsurance] = useState<PatientInsurance | null>(null);
  const [isLoading, setIsLoading] = useState(true);
  const [error, setError] = useState("");

  useEffect(() => {
    let active = true;
    getOwnInsurance()
      .then((item) => active && setInsurance(item))
      .catch((loadError) => active && setError(loadError instanceof FinalReleaseApiError ? loadError.message : "No fue posible cargar la simulación de ARS."))
      .finally(() => active && setIsLoading(false));
    return () => { active = false; };
  }, []);

  return <AppointmentShell allowedRole="Paciente">{() => <div className={styles.page}>
    <header className={styles.pageHeader}><div><p className={styles.eyebrow}>Seguros · HU-10</p><h1>ARS simulada</h1><p className={styles.description}>Consulta tu afiliación, cobertura, copago y autorización representados con datos ficticios controlados por NERQIA.</p></div></header>
    {error ? <p className={styles.error} role="alert">{error}</p> : null}
    {isLoading ? <div className={styles.empty}>Cargando información simulada…</div> : !insurance ? <div className={styles.empty}><strong>No tienes una afiliación simulada registrada.</strong><span>La administración puede asociar un plan ficticio para fines académicos.</span></div> : <div className={styles.insuranceHero}>
      <article className={styles.insuranceCard}><small>{insurance.arsName} · Datos ficticios</small><h2>{insurance.planName}</h2><p>Afiliado {insurance.affiliateNumber}</p><div className={styles.insuranceStats}><div><span>Cobertura</span><strong>{insurance.coveragePercentage}%</strong></div><div><span>Copago estimado</span><strong>{money(insurance.copay)}</strong></div><div><span>Afiliación</span><strong>{insurance.membershipStatus}</strong></div><div><span>Autorización</span><strong>{insurance.authorizationStatus}</strong></div></div></article>
      <aside className={styles.simulation}><strong>Simulación académica</strong><p>{insurance.simulationNotice}</p><p>Estos datos no confirman cobertura real ni sustituyen la validación de una aseguradora.</p></aside>
    </div>}
  </div>}</AppointmentShell>;
}
