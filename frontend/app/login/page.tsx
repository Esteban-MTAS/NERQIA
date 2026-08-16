"use client";

import Link from "next/link";
import { FormEvent, Suspense, useState } from "react";
import { useRouter, useSearchParams } from "next/navigation";
import { AuthShell } from "@/components/auth/AuthShell";
import { FormField } from "@/components/ui/FormField";
import { PrimaryButton } from "@/components/ui/PrimaryButton";
import { AuthApiError, login } from "@/services/auth-api";
import styles from "./login.module.css";

function LoginForm() {
  const router = useRouter();
  const searchParams = useSearchParams();
  const [isSubmitting, setIsSubmitting] = useState(false);
  const [formError, setFormError] = useState("");
  const registrationSucceeded = searchParams.get("registro") === "exitoso";
  const verificationSucceeded = searchParams.get("verificacion") === "exitosa";

  async function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    setIsSubmitting(true);
    setFormError("");

    const data = new FormData(event.currentTarget);

    try {
      await login({
        email: String(data.get("email") ?? ""),
        password: String(data.get("password") ?? ""),
      });
      router.replace("/inicio");
    } catch (error) {
      setFormError(
        error instanceof AuthApiError
          ? error.message
          : "No fue posible conectar con NERQIA. Intenta nuevamente.",
      );
    } finally {
      setIsSubmitting(false);
    }
  }

  return (
    <AuthShell
      eyebrow="Acceso seguro"
      title="Te damos la bienvenida"
      description="Ingresa con tu correo y contraseña para continuar a tu espacio de NERQIA."
      footer={
        <p>
          ¿Aún no tienes cuenta? <Link href="/registro">Regístrate como paciente</Link>
        </p>
      }
    >
      <form className={styles.form} onSubmit={handleSubmit} noValidate>
        {registrationSucceeded ? (
          <div className={styles.success} role="status">
            Tu cuenta fue creada. Ya puedes iniciar sesión.
          </div>
        ) : null}

        {verificationSucceeded ? (
          <div className={styles.success} role="status">
            Tu correo fue verificado correctamente. Ya puedes iniciar sesión.
          </div>
        ) : null}
        <FormField
          id="email"
          name="email"
          type="email"
          label="Correo electrónico"
          autoComplete="email"
          inputMode="email"
          placeholder="nombre@correo.com"
          required
          maxLength={256}
        />
        <FormField
          id="password"
          name="password"
          type="password"
          label="Contraseña"
          autoComplete="current-password"
          required
          maxLength={128}
        />
        {formError ? (
          <div className={styles.formError} role="alert">
            {formError}
          </div>
        ) : null}
        <PrimaryButton
          type="submit"
          isLoading={isSubmitting}
          loadingLabel="Iniciando sesión…"
        >
          Iniciar sesión
        </PrimaryButton>
      </form>
    </AuthShell>
  );
}

export default function LoginPage() {
  return (
    <Suspense>
      <LoginForm />
    </Suspense>
  );
}
