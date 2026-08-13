import type { ReactNode } from "react";
import { AuthBrand } from "./AuthBrand";
import styles from "./AuthShell.module.css";

type AuthShellProps = {
  eyebrow: string;
  title: string;
  description: string;
  children: ReactNode;
  footer: ReactNode;
};

export function AuthShell({
  eyebrow,
  title,
  description,
  children,
  footer,
}: AuthShellProps) {
  return (
    <main className={styles.page}>
      <section className={styles.identity} aria-label="Identidad de NERQIA">
        <AuthBrand />
        <div className={styles.identityCopy}>
          <p className={styles.identityEyebrow}>Atención médica, bien conectada</p>
          <h2>Tu salud comienza con una experiencia clara y segura.</h2>
          <p>
            Un espacio confiable para acceder a los servicios de NERQIA y
            mantener el control de tu atención.
          </p>
        </div>
        <div className={styles.securityNote}>
          <span aria-hidden="true">✓</span>
          <p>
            <strong>Acceso protegido</strong>
            Tus credenciales se procesan de forma segura.
          </p>
        </div>
      </section>

      <section className={styles.formArea}>
        <div className={styles.mobileBrand}>
          <AuthBrand compact />
        </div>
        <div className={styles.formCard}>
          <header className={styles.header}>
            <p className={styles.eyebrow}>{eyebrow}</p>
            <h1>{title}</h1>
            <p>{description}</p>
          </header>
          {children}
          <div className={styles.footer}>{footer}</div>
        </div>
      </section>
    </main>
  );
}
