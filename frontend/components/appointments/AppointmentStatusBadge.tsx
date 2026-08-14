import type { AppointmentStatus } from "@/types/appointments";
import styles from "./AppointmentStatusBadge.module.css";

export function AppointmentStatusBadge({ status }: { status: AppointmentStatus }) {
  const className: Record<AppointmentStatus, string> = {
    Programada: styles.programada,
    Presente: styles.presente,
    "En consulta": styles.enConsulta,
    Completada: styles.completada,
    Cancelada: styles.cancelada,
    "No asistió": styles.noAsistio,
  };
  return <span className={className[status]}>{status}</span>;
}
