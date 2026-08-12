import { apiBaseUrl } from "@/lib/config";
import type { HealthResponse } from "@/types/health";

export async function getApiHealth(
  signal?: AbortSignal,
): Promise<HealthResponse> {
  const response = await fetch(`${apiBaseUrl}/api/health`, {
    method: "GET",
    headers: { Accept: "application/json" },
    cache: "no-store",
    signal,
  });

  if (!response.ok) {
    throw new Error(`API health check failed with status ${response.status}.`);
  }

  return (await response.json()) as HealthResponse;
}
