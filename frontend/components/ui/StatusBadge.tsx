import styles from "./StatusBadge.module.css";

export function StatusBadge({ isActive }: { isActive: boolean }) {
  return (
    <span className={isActive ? styles.active : styles.inactive}>
      {isActive ? "Activo" : "Inactivo"}
    </span>
  );
}
