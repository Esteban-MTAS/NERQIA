"use client";

import Link from "next/link";
import { usePathname, useRouter } from "next/navigation";
import { useEffect, useState, type ReactNode } from "react";
import { AuthBrand } from "@/components/auth/AuthBrand";
import { AuthApiError, getCurrentUser, logout } from "@/services/auth-api";
import type { AuthenticatedUser } from "@/types/auth";
import styles from "./AdminShell.module.css";

type AdminShellProps = {
  children: ReactNode;
};

const links = [
  { href: "/admin", label: "Resumen" },
  { href: "/admin/usuarios", label: "Usuarios" },
  { href: "/admin/medicos", label: "Médicos" },
  { href: "/admin/especialidades", label: "Especialidades" },
  { href: "/admin/citas", label: "Citas" },
  { href: "/admin/ars", label: "ARS y planes" },
];

export function AdminShell({ children }: AdminShellProps) {
  const pathname = usePathname();
  const router = useRouter();
  const [user, setUser] = useState<AuthenticatedUser | null>(null);
  const [error, setError] = useState("");

  useEffect(() => {
    let active = true;
    getCurrentUser()
      .then((currentUser) => {
        if (!active) return;
        if (currentUser.role !== "Administrador") {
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
        setError("No fue posible validar el acceso administrativo.");
      });

    return () => {
      active = false;
    };
  }, [router]);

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
        <button type="button" onClick={() => router.replace("/login")}>
          Volver al inicio de sesión
        </button>
      </main>
    );
  }

  if (!user) {
    return (
      <main className={styles.centered} aria-live="polite">
        <span className={styles.loader} aria-hidden="true" />
        <p>Validando acceso administrativo…</p>
      </main>
    );
  }

  return (
    <div className={styles.shell}>
      <aside className={styles.sidebar}>
       <AuthBrand compact href="/admin" />
        <div className={styles.sectionLabel}>Administración</div>
        <nav className={styles.navigation} aria-label="Administración médica">
          {links.map((link) => (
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
          <span>{`${user.firstName} ${user.lastName}`}</span>
          <small>{user.email}</small>
          <button type="button" onClick={handleLogout}>
            Cerrar sesión
          </button>
        </div>
      </aside>
      <main className={styles.main}>{children}</main>
    </div>
  );
}
