"use client";

import { useEffect, useState } from "react";
import { getApiHealth } from "@/services/health-api";
import styles from "./SystemStatus.module.css";

type ApiState = "checking" | "ok" | "unavailable";

const healthAttempts = 5;
const healthRetryDelayMs = 1_000;

function wait(delayMs: number, signal: AbortSignal) {
  return new Promise<void>((resolve, reject) => {
    const timeoutId = window.setTimeout(resolve, delayMs);

    signal.addEventListener(
      "abort",
      () => {
        window.clearTimeout(timeoutId);
        reject(signal.reason);
      },
      { once: true },
    );
  });
}

async function checkApiWithRetry(signal: AbortSignal) {
  for (let attempt = 1; attempt <= healthAttempts; attempt += 1) {
    try {
      const response = await getApiHealth(signal);

      if (response.status === "ok") {
        return true;
      }
    } catch {
      if (signal.aborted) {
        throw signal.reason;
      }
    }

    if (attempt < healthAttempts) {
      await wait(healthRetryDelayMs, signal);
    }
  }

  return false;
}

export function SystemStatus() {
  const [apiState, setApiState] = useState<ApiState>("checking");

  useEffect(() => {
    const controller = new AbortController();

    checkApiWithRetry(controller.signal)
      .then((isAvailable) => {
        setApiState(isAvailable ? "ok" : "unavailable");
      })
      .catch(() => {
        if (!controller.signal.aborted) {
          setApiState("unavailable");
        }
      });

    return () => controller.abort();
  }, []);

  const apiLabel = {
    checking: "Comprobando",
    ok: "OK",
    unavailable: "No disponible",
  }[apiState];

  return (
    <dl className={styles.statusList} aria-live="polite">
      <div className={styles.statusRow}>
        <dt>Frontend</dt>
        <dd className={styles.ok}>OK</dd>
      </div>
      <div className={styles.statusRow}>
        <dt>API</dt>
        <dd className={styles[apiState]}>{apiLabel}</dd>
      </div>
    </dl>
  );
}
