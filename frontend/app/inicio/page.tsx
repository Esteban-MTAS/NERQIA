"use client";

import { useEffect, useState } from "react";
import { useRouter } from "next/navigation";
import Link from "next/link";
import { AuthBrand } from "@/components/auth/AuthBrand";
import { PrimaryButton } from "@/components/ui/PrimaryButton";
import {
  AuthApiError,
  getCurrentUser,
  logout,
  verifyRoleAccess,
} from "@/services/auth-api";
import type { AuthenticatedUser, UserRole } from "@/types/auth";
import styles from "./inicio.module.css";

const roleExperience: Record<
  UserRole,
  { eyebrow: string; title: string; description: string }
> = {
  Paciente: {
    eyebrow: "Espacio del paciente",
    title: "Tu atención comienza aquí",
    description:
      "Busca médicos por especialidad, reserva horarios disponibles y consulta el estado de tus citas.",
  },
  Medico: {
    eyebrow: "Espacio médico",
    title: "Acceso médico verificado",
    description:
      "Publica tu disponibilidad y consulta únicamente tu agenda médica para organizar la atención.",
  },
  Recepcionista: {
    eyebrow: "Espacio de recepción",
    title: "La jornada comienza aquí",
    description:
      "Confirma llegadas, busca citas y pacientes y gestiona únicamente la información administrativa autorizada.",
  },
  Administrador: {
    eyebrow: "Espacio administrativo",
    title: "Acceso administrativo verificado",
    description:
      "Supervisa usuarios, pacientes, médicos, especialidades, citas, ARS, seguros y automatizaciones desde un panel central.",
  },
};

export default function ProtectedHomePage() {
  const router = useRouter();
  const [user, setUser] = useState<AuthenticatedUser | null>(null);
  const [error, setError] = useState("");
  const [isLoggingOut, setIsLoggingOut] = useState(false);

  useEffect(() => {
    let active = true;

    async function loadSession() {
      try {
        const currentUser = await getCurrentUser();
        await verifyRoleAccess(currentUser.role);
        if (active) {
          setUser(currentUser);
        }
      } catch (loadError) {
        if (!active) return;

        if (loadError instanceof AuthApiError && loadError.status === 401) {
          router.replace("/login");
          return;
        }

        setError(
          loadError instanceof AuthApiError
            ? loadError.message
            : "No fue posible validar tu sesión.",
        );
      }
    }

    loadSession();
    return () => {
      active = false;
    };
  }, [router]);

  async function handleLogout() {
    setIsLoggingOut(true);
    try {
      await logout();
    } finally {
      router.replace("/login");
      router.refresh();
    }
  }

  if (error) {
    return (
      <main className={styles.centeredState}>
        <div className={styles.stateCard} role="alert">
          <p className={styles.stateEyebrow}>Acceso no disponible</p>
          <h1>No pudimos abrir tu espacio</h1>
          <p>{error}</p>
          <PrimaryButton type="button" onClick={() => router.replace("/login")}>
            Volver al inicio de sesión
          </PrimaryButton>
        </div>
      </main>
    );
  }

  if (!user) {
    return (
      <main className={styles.centeredState} aria-live="polite">
        <div className={styles.loader} aria-hidden="true" />
        <p>Validando tu acceso seguro…</p>
      </main>
    );
  }

  const experience = roleExperience[user.role];

  return (
    <main className={styles.page}>
      <nav className={styles.navbar} aria-label="Navegación principal">
        <AuthBrand compact href="/inicio" />
        <div className={styles.account}>
          <div>
            <strong>{`${user.firstName} ${user.lastName}`}</strong>
            <span>{user.role}</span>
          </div>
          <button type="button" onClick={handleLogout} disabled={isLoggingOut}>
            {isLoggingOut ? "Cerrando…" : "Cerrar sesión"}
          </button>
        </div>
      </nav>

      <section className={styles.content} aria-labelledby="protected-title">
        <div className={styles.hero}>
          <div>
            <p className={styles.eyebrow}>{experience.eyebrow}</p>
            <h1 id="protected-title">{experience.title}</h1>
            <p className={styles.description}>{experience.description}</p>
          </div>
          <div className={styles.accessBadge}>
            <span aria-hidden="true">✓</span>
            <div>
              <strong>Sesión protegida</strong>
              <p>Acceso autorizado para {user.role}</p>
            </div>
          </div>
        </div>

        <div className={styles.cards}>
          <article className={styles.card}>
            <p>Cuenta</p>
            <h2>{user.email}</h2>
            <span>Correo de acceso verificado por la sesión</span>
          </article>
          <article className={styles.card}>
            <p>Rol activo</p>
            <h2>{user.role}</h2>
            <span>Solo se muestran recursos autorizados para este rol</span>
          </article>
          {user.role === "Administrador" ? (
            <article className={styles.card}>
              <p>Gestión médica</p>
              <h2>Catálogo administrativo</h2>
              <span>Administra médicos y especialidades con controles de acceso.</span>
              <Link className={styles.adminLink} href="/admin">
                Abrir administración
              </Link>
            </article>
          ) : null}
          {user.role === "Paciente" ? (
            <article className={styles.card}>
              <p>Citas</p>
              <h2>Reserva y seguimiento</h2>
              <span>Consulta médicos, horarios disponibles y el estado de tus citas.</span>
              <Link className={styles.adminLink} href="/citas">
                Gestionar mis citas
              </Link>
            </article>
          ) : null}
          {user.role === "Medico" ? (
            <article className={styles.card}>
              <p>Agenda</p>
              <h2>Jornada médica</h2>
              <span>Publica horarios y revisa las citas asignadas exclusivamente a tu perfil.</span>
              <Link className={styles.adminLink} href="/agenda">
                Abrir mi agenda
              </Link>
            </article>
          ) : null}
          {user.role === "Recepcionista" ? (
            <>
              <article className={styles.card}>
                <p>Recepción</p>
                <h2>Llegadas y citas</h2>
                <span>Consulta la agenda operativa y actualiza estados sin acceder a información clínica.</span>
                <Link className={styles.adminLink} href="/recepcion">
                  Abrir recepción
                </Link>
              </article>
              <article className={styles.card}>
                <p>ARS</p>
                <h2>ARS del paciente</h2>
                <span>Busca al paciente por su cita y registra o actualiza su ARS y plan de salud.</span>
                <Link className={styles.adminLink} href="/recepcion/ars">
                  Gestionar ARS
                </Link>
              </article>
            </>
          ) : null}
        </div>
      </section>
    </main>
  );
}
