"use client";

import { useEffect, useMemo, useState } from "react";
import { AppointmentShell } from "@/components/appointments/AppointmentShell";
import { FinalReleaseApiError, getOwnInsurance } from "@/services/final-release-api";
import type { PatientInsurance } from "@/types/final-release";
import styles from "../finalization.module.css";

const money = (value: number) =>
  new Intl.NumberFormat("es-DO", {
    style: "currency",
    currency: "DOP",
  }).format(value);

const formatDate = (value: string | null) => {
  if (!value) return "No especificada";

  return new Intl.DateTimeFormat("es-DO", {
    dateStyle: "medium",
    timeZone: "UTC",
  }).format(new Date(`${value}T00:00:00Z`));
};

export default function PatientInsurancePage() {
  const [insurance, setInsurance] = useState<PatientInsurance | null>(null);
  const [isLoading, setIsLoading] = useState(true);
  const [error, setError] = useState("");

  useEffect(() => {
    let active = true;

    getOwnInsurance()
      .then((item) => {
        if (active) setInsurance(item);
      })
      .catch((loadError) => {
        if (!active) return;

        setError(
          loadError instanceof FinalReleaseApiError
            ? loadError.message
            : "No fue posible cargar la información de ARS.",
        );
      })
      .finally(() => {
        if (active) setIsLoading(false);
      });

    return () => {
      active = false;
    };
  }, []);

  const coverageGroups = useMemo(() => {
    if (!insurance) return [];

    const groups = new Map<string, PatientInsurance["coverages"]>();

    for (const coverage of insurance.coverages) {
      const current = groups.get(coverage.category) ?? [];
      current.push(coverage);
      groups.set(coverage.category, current);
    }

    return Array.from(groups.entries());
  }, [insurance]);

  return (
    <AppointmentShell allowedRole="Paciente">
      {() => (
        <div className={styles.page}>
          <header className={styles.pageHeader}>
            <div>
              <p className={styles.eyebrow}>Seguros · HU-10</p>
              <h1>Mi ARS</h1>
              <p className={styles.description}>
                Consulta la ARS y el plan registrados en tu perfil, junto con
                información pública de cobertura disponible en NERQIA.
              </p>
            </div>
          </header>

          {error ? (
            <p className={styles.error} role="alert">
              {error}
            </p>
          ) : null}

          {isLoading ? (
            <div className={styles.empty}>Cargando información de ARS…</div>
          ) : !insurance ? (
            <div className={styles.empty}>
              <strong>No tienes una afiliación de ARS registrada.</strong>
              <span>
                La recepción o administración puede registrar tu ARS y plan.
              </span>
            </div>
          ) : (
            <>
              <div className={styles.insuranceHero}>
                <article className={styles.insuranceCard}>
                  <small>{insurance.arsName}</small>
                  <h2>{insurance.planName}</h2>
                  <p>Afiliado {insurance.affiliateNumber}</p>

                  <div className={styles.insuranceStats}>
                    <div>
                      <span>Cobertura general</span>
                      <strong>{insurance.coveragePercentage}%</strong>
                    </div>
                    <div>
                      <span>Copago estimado</span>
                      <strong>{money(insurance.copay)}</strong>
                    </div>
                    <div>
                      <span>Afiliación</span>
                      <strong>{insurance.membershipStatus}</strong>
                    </div>
                    <div>
                      <span>Autorización</span>
                      <strong>{insurance.authorizationStatus}</strong>
                    </div>
                  </div>
                </article>

                <aside className={styles.insuranceNotice}>
                  <strong>Información del plan</strong>

                  <p>
                    {insurance.coverageSummary ||
                      "NERQIA dispone de información de cobertura asociada a este plan."}
                  </p>

                  <p>
                    Verificada: <strong>{formatDate(insurance.verifiedAt)}</strong>
                  </p>

                  {insurance.sourceUrl ? (
                    <p>
                      <a
                        href={insurance.sourceUrl}
                        target="_blank"
                        rel="noreferrer"
                      >
                        Consultar fuente pública
                      </a>
                    </p>
                  ) : null}

                  <p>
                    La información es de carácter informativo. La vigencia,
                    elegibilidad, autorización y cobertura definitiva deben
                    confirmarse directamente con la ARS correspondiente.
                  </p>
                </aside>
              </div>

              <section className={styles.section}>
                <div className={styles.sectionHeader}>
                  <div>
                    <h2>Coberturas del plan</h2>
                    <p className={styles.muted}>
                      {insurance.coverages.length === 0
                        ? "No hay coberturas detalladas registradas para este plan."
                        : `${insurance.coverages.length} servicios o coberturas registradas.`}
                    </p>
                  </div>
                </div>

                {coverageGroups.length === 0 ? (
                  <div className={styles.empty}>
                    No hay información detallada disponible para este plan.
                  </div>
                ) : (
                  coverageGroups.map(([category, coverages]) => (
                    <div key={category}>
                      <h3>{category}</h3>

                      <div className={styles.list}>
                        {coverages.map((coverage) => (
                          <article className={styles.listItem} key={coverage.id}>
                            <div>
                              <strong>{coverage.serviceName}</strong>
                              <span>{coverage.coverageText}</span>

                              {coverage.coveragePercentage !== null ? (
                                <span>
                                  Cobertura: {coverage.coveragePercentage}%
                                </span>
                              ) : null}

                              {coverage.limitAmount !== null ? (
                                <span>
                                  Límite: {money(coverage.limitAmount)}
                                  {coverage.limitUnit
                                    ? ` · ${coverage.limitUnit}`
                                    : ""}
                                </span>
                              ) : null}

                              {coverage.requiresAuthorization !== null ? (
                                <span>
                                  {coverage.requiresAuthorization
                                    ? "Requiere autorización"
                                    : "No requiere autorización"}
                                </span>
                              ) : null}

                              <span>
                                Fuente: {coverage.sourceTag} · Verificada{" "}
                                {formatDate(coverage.verifiedAt)}
                              </span>
                            </div>

                            <div className={styles.actions}>
                              <a
                                className={styles.quietButton}
                                href={coverage.sourceUrl}
                                target="_blank"
                                rel="noreferrer"
                              >
                                Ver fuente
                              </a>
                            </div>
                          </article>
                        ))}
                      </div>
                    </div>
                  ))
                )}
              </section>
            </>
          )}
        </div>
      )}
    </AppointmentShell>
  );
}