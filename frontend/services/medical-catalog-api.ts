import { apiBaseUrl } from "@/lib/config";
import type {
  ApiProblem,
  CreateDoctorInput,
  Doctor,
  Specialty,
  UpdateDoctorInput,
} from "@/types/medical-catalog";

export class MedicalCatalogApiError extends Error {
  constructor(
    message: string,
    public readonly status: number,
    public readonly fieldErrors: Record<string, string[]> = {},
  ) {
    super(message);
  }
}

async function catalogFetch(path: string, init?: RequestInit) {
  const response = await fetch(`${apiBaseUrl}${path}`, {
    ...init,
    credentials: "include",
    headers: {
      Accept: "application/json",
      ...(init?.body ? { "Content-Type": "application/json" } : {}),
      ...init?.headers,
    },
    cache: "no-store",
  });

  if (!response.ok) {
    let problem: ApiProblem = {};
    try {
      problem = (await response.json()) as ApiProblem;
    } catch {
      // A controlled generic message is used below.
    }

    throw new MedicalCatalogApiError(
      problem.detail ?? problem.title ?? "No fue posible completar la operación.",
      response.status,
      problem.errors ?? {},
    );
  }

  return response;
}

export async function getDoctors(search = ""): Promise<Doctor[]> {
  const query = search.trim() ? `?search=${encodeURIComponent(search.trim())}` : "";
  const response = await catalogFetch(`/api/admin/doctors${query}`);
  return (await response.json()) as Doctor[];
}

export async function createDoctor(input: CreateDoctorInput): Promise<Doctor> {
  const response = await catalogFetch("/api/admin/doctors", {
    method: "POST",
    body: JSON.stringify(input),
  });
  return (await response.json()) as Doctor;
}

export async function updateDoctor(
  id: string,
  input: UpdateDoctorInput,
): Promise<Doctor> {
  const response = await catalogFetch(`/api/admin/doctors/${id}`, {
    method: "PUT",
    body: JSON.stringify(input),
  });
  return (await response.json()) as Doctor;
}

export async function changeDoctorStatus(
  id: string,
  isActive: boolean,
): Promise<Doctor> {
  const response = await catalogFetch(`/api/admin/doctors/${id}/status`, {
    method: "PATCH",
    body: JSON.stringify({ isActive }),
  });
  return (await response.json()) as Doctor;
}

export async function getSpecialties(search = ""): Promise<Specialty[]> {
  const query = search.trim() ? `?search=${encodeURIComponent(search.trim())}` : "";
  const response = await catalogFetch(`/api/admin/specialties${query}`);
  return (await response.json()) as Specialty[];
}

export async function createSpecialty(name: string): Promise<Specialty> {
  const response = await catalogFetch("/api/admin/specialties", {
    method: "POST",
    body: JSON.stringify({ name }),
  });
  return (await response.json()) as Specialty;
}

export async function updateSpecialty(
  id: string,
  name: string,
): Promise<Specialty> {
  const response = await catalogFetch(`/api/admin/specialties/${id}`, {
    method: "PUT",
    body: JSON.stringify({ name }),
  });
  return (await response.json()) as Specialty;
}

export async function changeSpecialtyStatus(
  id: string,
  isActive: boolean,
): Promise<Specialty> {
  const response = await catalogFetch(`/api/admin/specialties/${id}/status`, {
    method: "PATCH",
    body: JSON.stringify({ isActive }),
  });
  return (await response.json()) as Specialty;
}
