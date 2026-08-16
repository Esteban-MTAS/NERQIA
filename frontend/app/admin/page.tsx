"use client";

import Link from "next/link";
import { useEffect, useState } from "react";
import { AdminShell } from "@/components/admin/AdminShell";
import {
  FinalReleaseApiError,
  getAdminDashboard,
} from "@/services/final-release-api";
import type { AdminDashboard } from "@/types/final-release";
import styles from "../finalization.module.css";

const modules = [
  { href: "/admin/usuarios", label: "Usuarios y pacientes" },
  { href: "/admin/medicos", label: "Médicos" },
  { href: "/admin/especialidades", label: "Especialidades" },
  { href: "/admin/citas", label: "Citas y estados" },
  { href: "/admin/ars", label: "ARS y planes" },
];

export default function AdminDashboardPage() {
  const [dashboard, setDashboard] =
    useState<AdminDashboard | null>(null);

  const [error, setError] = useState("");

  useEffect(() => {
    let active = true;

    getAdminDashboard()
      .then((item) => {
        if (active) setDashboard(item);
      })
      .catch((loadError) => {
        if (!active) return;

        setError(
          loadError instanceof FinalReleaseApiError
            ? loadError.message
            : "No fue posible cargar el panel.",
        );
      });

    return () => {
      active = false;
    };
  }, []);

  const metrics = dashboard
    ? [
        ["Pacientes activos", dashboard.activePatients],
        ["Médicos activos", dashboard.activeDoctors],
        ["Especialidades activas", dashboard.activeSpecialties],
        ["Citas de hoy", dashboard.todayAppointments],
        ["Usuarios activos", dashboard.activeUsers],
        ["Planes ARS activos", dashboard.activeArsPlans],
      ] as const
    : [];

  return (
    <AdminShell>
      <div className={styles.page}>
        <header className={styles.pageHeader}>
          <div>
            <p className={styles.eyebrow}>
              Administración · HU-12
            </p>

            <h1>Operación central</h1>

            <p className={styles.description}>
              Supervisa los recursos principales y conserva la
              integridad histórica mediante estados y desactivaciones.
            </p>
          </div>
        </header>

        {error ? (
          <p className={styles.error} role="alert">
            {error}
          </p>
        ) : null}

        <section
          className={styles.dashboardGrid}
          aria-label="Resumen administrativo"
        >
          {metrics.length === 0 ? (
            <div className={styles.empty}>
              Cargando indicadores…
            </div>
          ) : (
            metrics.map(([label, value]) => (
              <article
                className={styles.dashboardCard}
                key={label}
              >
                <span>{label}</span>
                <strong>{value}</strong>
              </article>
            ))
          )}
        </section>

        <section className={styles.section}>
          <div className={styles.sectionHeader}>
            <div>
              <h2>Módulos de gestión</h2>
              <p className={styles.muted}>
                Accesos exclusivos del rol Administrador.
              </p>
            </div>
          </div>

          <div className={styles.cardGrid}>
            {modules.map((module) => (
              <Link
                className={styles.card}
                href={module.href}
                key={module.href}
              >
                <div className={styles.identity}>
                  <strong>{module.label}</strong>
                  <span>Abrir módulo administrativo</span>
                </div>
              </Link>
            ))}
          </div>
        </section>
      </div>
    </AdminShell>
  );
}