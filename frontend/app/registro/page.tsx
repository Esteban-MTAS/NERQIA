"use client";

import Link from "next/link";
import { FormEvent, useState } from "react";
import { useRouter } from "next/navigation";
import { AuthShell } from "@/components/auth/AuthShell";
import { FormField } from "@/components/ui/FormField";
import { PrimaryButton } from "@/components/ui/PrimaryButton";
import { AuthApiError, registerPatient } from "@/services/auth-api";
import styles from "./registro.module.css";

type FieldErrors = Record<string, string[]>;

export default function RegistrationPage() {
  const router = useRouter();
  const [isSubmitting, setIsSubmitting] = useState(false);
  const [fieldErrors, setFieldErrors] = useState<FieldErrors>({});
  const [formError, setFormError] = useState("");

  async function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    setIsSubmitting(true);
    setFieldErrors({});
    setFormError("");

    const data = new FormData(event.currentTarget);

    try {
      await registerPatient({
        firstName: String(data.get("firstName") ?? ""),
        lastName: String(data.get("lastName") ?? ""),
        email: String(data.get("email") ?? ""),
        phoneNumber: String(data.get("phoneNumber") ?? "") || undefined,
        password: String(data.get("password") ?? ""),
        confirmPassword: String(data.get("confirmPassword") ?? ""),
      });
      router.push("/login?registro=exitoso");
    } catch (error) {
      if (error instanceof AuthApiError) {
        setFieldErrors(error.fieldErrors);
        setFormError(error.message);
      } else {
        setFormError("No fue posible conectar con NERQIA. Intenta nuevamente.");
      }
    } finally {
      setIsSubmitting(false);
    }
  }

  const errorFor = (name: string) => fieldErrors[name]?.[0];

  return (
    <AuthShell
      eyebrow="Registro de paciente"
      title="Crea tu cuenta"
      description="Completa tus datos para comenzar. Tu cuenta será creada automáticamente con acceso de paciente."
      footer={
        <p>
          ¿Ya tienes una cuenta? <Link href="/login">Inicia sesión</Link>
        </p>
      }
    >
      <form className={styles.form} onSubmit={handleSubmit} noValidate>
        <div className={styles.twoColumns}>
          <FormField
            id="firstName"
            name="firstName"
            label="Nombre"
            autoComplete="given-name"
            placeholder="Tu nombre"
            required
            minLength={2}
            maxLength={80}
            error={errorFor("firstName")}
          />
          <FormField
            id="lastName"
            name="lastName"
            label="Apellido"
            autoComplete="family-name"
            placeholder="Tu apellido"
            required
            minLength={2}
            maxLength={80}
            error={errorFor("lastName")}
          />
        </div>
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
          error={errorFor("email")}
        />
        <FormField
          id="phoneNumber"
          name="phoneNumber"
          type="tel"
          label="Teléfono (opcional)"
          autoComplete="tel"
          inputMode="tel"
          placeholder="809 555 0101"
          maxLength={30}
          error={errorFor("phoneNumber")}
        />
        <FormField
          id="password"
          name="password"
          type="password"
          label="Contraseña"
          autoComplete="new-password"
          required
          minLength={10}
          maxLength={128}
          hint="Mínimo 10 caracteres, con mayúscula, minúscula, número y símbolo."
          error={errorFor("password")}
        />
        <FormField
          id="confirmPassword"
          name="confirmPassword"
          type="password"
          label="Confirmar contraseña"
          autoComplete="new-password"
          required
          minLength={10}
          maxLength={128}
          error={errorFor("confirmPassword")}
        />
        {formError ? (
          <div className={styles.formError} role="alert">
            {formError}
          </div>
        ) : null}
        <PrimaryButton
          type="submit"
          isLoading={isSubmitting}
          loadingLabel="Creando cuenta…"
        >
          Crear cuenta
        </PrimaryButton>
      </form>
    </AuthShell>
  );
}
