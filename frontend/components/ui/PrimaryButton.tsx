import type { ButtonHTMLAttributes } from "react";
import styles from "./PrimaryButton.module.css";

type PrimaryButtonProps = ButtonHTMLAttributes<HTMLButtonElement> & {
  loadingLabel?: string;
  isLoading?: boolean;
};

export function PrimaryButton({
  children,
  isLoading = false,
  loadingLabel = "Procesando…",
  disabled,
  ...props
}: PrimaryButtonProps) {
  return (
    <button className={styles.button} disabled={disabled || isLoading} {...props}>
      {isLoading ? loadingLabel : children}
    </button>
  );
}
