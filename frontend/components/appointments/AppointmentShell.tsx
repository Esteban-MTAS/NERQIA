"use client";

import Link from "next/link";
import { usePathname, useRouter } from "next/navigation";
import { useEffect, useState, type ReactNode } from "react";
import { AuthBrand } from "@/components/auth/AuthBrand";
import { AuthApiError, getCurrentUser, logout } from "@/services/auth-api";
import type { AuthenticatedUser, UserRole } from "@/types/auth";
import styles from "./AppointmentShell.module.css";

type AppointmentShellProps = {
  allowedRole: UserRole;
  children: (user: AuthenticatedUser) => ReactNode;
};

export function AppointmentShell({ allowedRole, children }: AppointmentShellProps) {
  const router = useRouter();
  const pathname = usePathname();
  const [user, setUser] = useState<AuthenticatedUser | null>(null);
  const [error, setError] = useState("");

  useEffect(() => {
    let active = true;
    getCurrentUser()
      .then((currentUser) => {
        if (!active) return;
        if (currentUser.role !== allowedRole) {
          router.replace("/inicio");
          return;
        }
        setUser(currentUser);
      })
      .catch((loadError) => {
        if (!active) return;
        if (loadError instanceof AuthApiError && loadError.status === 401) {
          router.replace("/login");
          return;
        }
        setError("No fue posible validar tu acceso.");
      });
    return () => {
      active = false;
    };
  }, [allowedRole, router]);

  async function handleLogout() {
    await logout();
    router.replace("/login");
    router.refresh();
  }

  if (error) {
    return (
      <main className={styles.centered} role="alert">
        <h1>Acceso no disponible</h1>
        <p>{error}</p>
      </main>
    );
  }

  if (!user) {
    return (
      <main className={styles.centered} aria-live="polite">
        <span className={styles.loader} aria-hidden="true" />
        <p>Preparando tu espacio seguro…</p>
      </main>
    );
  }

  const links: Record<UserRole, { href: string; label: string }[]> = {
    Paciente: [
      { href: "/citas", label: "Mis citas" },
      { href: "/historial", label: "Historial" },
      { href: "/seguro", label: "Mi ARS" },
    ],
    Medico: [{ href: "/agenda", label: "Agenda médica" }],
    Recepcionista: [{ href: "/recepcion", label: "Recepción" }],
    Administrador: [{ href: "/admin", label: "Administración" }],
  };

  return (
    <div className={styles.shell}>
      <header className={styles.header}>
      <AuthBrand compact href="/inicio" />
        <nav aria-label="Navegación de citas">
          {links[allowedRole].map((link) => (
            <Link
              key={link.href}
              className={pathname === link.href ? styles.activeLink : styles.link}
              href={link.href}
            >
              {link.label}
            </Link>
          ))}
        </nav>
        <div className={styles.account}>
          <div>
            <strong>{`${user.firstName} ${user.lastName}`}</strong>
            <span>{user.role}</span>
          </div>
          <button type="button" onClick={handleLogout}>Cerrar sesión</button>
        </div>
      </header>
      <main className={styles.main}>{children(user)}</main>
    </div>
  );
}
