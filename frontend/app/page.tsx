import Image from "next/image";
import { SystemStatus } from "@/components/SystemStatus";
import styles from "./page.module.css";

export default function Home() {
  return (
    <main className={styles.page}>
      <section className={styles.card} aria-labelledby="page-title">
        <Image
          className={styles.logo}
          src="/brand/nerqia-logo.png"
          alt="Logo oficial de NERQIA"
          width={180}
          height={180}
          priority
        />
        <div>
          <p className={styles.eyebrow}>Arquitectura técnica</p>
          <h1 id="page-title">NERQIA</h1>
          <p className={styles.description}>
            Base de Next.js conectada con ASP.NET Core Web API.
          </p>
        </div>
        <SystemStatus />
      </section>
    </main>
  );
}
