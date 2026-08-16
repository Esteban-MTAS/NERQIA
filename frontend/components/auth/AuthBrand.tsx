import Image from "next/image";
import Link from "next/link";
import styles from "./AuthBrand.module.css";

type AuthBrandProps = {
  compact?: boolean;
  href?: string;
};

export function AuthBrand({ compact = false, href = "/" }: AuthBrandProps) {
  return (
    <Link className={styles.brand} href={href} aria-label="Ir al inicio de NERQIA">
      <Image
        className={styles.logo}
        src="/brand/nerqia-logo.png"
        alt="Logo oficial de NERQIA"
        width={compact ? 48 : 58}
        height={compact ? 48 : 58}
        priority
      />
      <span className={styles.wordmark}>NERQIA</span>
    </Link>
  );
}
