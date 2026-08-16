import { apiBaseUrl } from "@/lib/config";
import type { ApiProblem } from "@/types/auth";
import type { Appointment, AvailabilitySlot, BookingDoctor, BookingSpecialty } from "@/types/appointments";
import type {
  AdminDashboard,
  AdminUser,
  ArsPlan,
  ArsProvider,
  ClinicalHistoryItem,
  CompleteConsultationInput,
  CreateStaffUserInput,
  PatientInsurance,
  ReceptionAppointment,
  RescheduleInput,
  UpdateAdminUserInput,
} from "@/types/final-release";

export class FinalReleaseApiError extends Error {
  constructor(
    message: string,
    public readonly status: number,
    public readonly fieldErrors: Record<string, string[]> = {},
  ) {
    super(message);
  }
}

async function request<T>(path: string, init?: RequestInit): Promise<T> {
  const response = await fetch(`${apiBaseUrl}${path}`, {
    ...init,
    credentials: "include",
    cache: "no-store",
    headers: {
      Accept: "application/json",
      ...(init?.body ? { "Content-Type": "application/json" } : {}),
      ...init?.headers,
    },
  });
  if (!response.ok) {
    let problem: ApiProblem = {};
    try {
      problem = (await response.json()) as ApiProblem;
    } catch {
      // A controlled fallback is used below.
    }
    throw new FinalReleaseApiError(
      problem.detail ?? problem.title ?? "No fue posible completar la operación.",
      response.status,
      problem.errors ?? {},
    );
  }
  if (response.status === 204) return null as T;
  return (await response.json()) as T;
}

const query = (values: Record<string, string | undefined>) => {
  const params = new URLSearchParams();
  Object.entries(values).forEach(([key, value]) => {
    if (value) params.set(key, value);
  });
  const encoded = params.toString();
  return encoded ? `?${encoded}` : "";
};

export const getReceptionAppointments = (date: string, search = "") =>
  request<ReceptionAppointment[]>(`/api/reception/appointments${query({ date, search })}`);
export const receptionCheckIn = (id: string) =>
  request<ReceptionAppointment>(`/api/reception/appointments/${id}/check-in`, { method: "PATCH" });
export const receptionNoShow = (id: string) =>
  request<ReceptionAppointment>(`/api/reception/appointments/${id}/no-show`, { method: "PATCH" });
export const receptionCancel = (id: string) =>
  request<ReceptionAppointment>(`/api/reception/appointments/${id}/cancel`, { method: "PATCH" });
export const receptionReschedule = (id: string, input: RescheduleInput) =>
  request<ReceptionAppointment>(`/api/reception/appointments/${id}/reschedule`, {
    method: "PATCH",
    body: JSON.stringify(input),
  });
export const getReceptionSpecialties = () =>
  request<BookingSpecialty[]>("/api/reception/booking/specialties");
export const getReceptionDoctors = (specialtyId: string) =>
  request<BookingDoctor[]>(`/api/reception/booking/doctors?specialtyId=${encodeURIComponent(specialtyId)}`);
export const getReceptionSlots = (doctorId: string, date: string) =>
  request<AvailabilitySlot[]>(`/api/reception/booking/availability${query({ doctorId, date })}`);

export const getReceptionArsProviders = () =>
  request<ArsProvider[]>("/api/reception/insurance/providers");
export const getReceptionArsPlans = (providerId = "") =>
  request<ArsPlan[]>(`/api/reception/insurance/plans${query({ providerId })}`);
export const getReceptionPatientInsurance = (patientUserId: string) =>
  request<PatientInsurance | null>(`/api/reception/insurance/patients/${encodeURIComponent(patientUserId)}`);
export const saveReceptionPatientInsurance = (patientUserId: string, input: {
  arsPlanId: string;
  affiliateNumber: string;
  membershipStatus: string;
  authorizationStatus: string;
}) => request<PatientInsurance>(`/api/reception/insurance/patients/${encodeURIComponent(patientUserId)}`, {
  method: "PUT",
  body: JSON.stringify(input),
});

export const startConsultation = (appointmentId: string) =>
  request<{ appointmentId: string; status: string }>(`/api/doctor/appointments/${appointmentId}/start-consultation`, { method: "PATCH" });
export const completeConsultation = (appointmentId: string, input: CompleteConsultationInput) =>
  request<ClinicalHistoryItem>(`/api/doctor/appointments/${appointmentId}/consultation`, {
    method: "POST",
    body: JSON.stringify(input),
  });
export const getOwnHistory = () => request<ClinicalHistoryItem[]>("/api/patient/history");
export const getDoctorPatientHistory = (patientUserId: string) =>
  request<ClinicalHistoryItem[]>(`/api/doctor/patients/${encodeURIComponent(patientUserId)}/history`);

export const getOwnInsurance = () => request<PatientInsurance | null>("/api/patient/insurance");

export const getAdminDashboard = () => request<AdminDashboard>("/api/admin/dashboard");
export const getAdminUsers = (role = "", search = "") =>
  request<AdminUser[]>(`/api/admin/users${query({ role, search })}`);
export const createStaffUser = (input: CreateStaffUserInput) =>
  request<AdminUser>("/api/admin/users", { method: "POST", body: JSON.stringify(input) });
export const updateAdminUser = (userId: string, input: UpdateAdminUserInput) =>
  request<AdminUser>(`/api/admin/users/${encodeURIComponent(userId)}`, {
    method: "PUT",
    body: JSON.stringify(input),
  });

export const setAdminUserActive = (userId: string, isActive: boolean) =>
  request<AdminUser>(`/api/admin/users/${encodeURIComponent(userId)}/active`, {
    method: "PATCH",
    body: JSON.stringify({ isActive }),
  });

export const deleteAdminUser = (userId: string) =>
  request<void>(`/api/admin/users/${encodeURIComponent(userId)}`, {
    method: "DELETE",
  });
export const getAdminAppointments = (date = "", search = "") =>
  request<ReceptionAppointment[]>(`/api/admin/appointments${query({ date, search })}`);
export const adminCancelAppointment = (id: string) =>
  request<ReceptionAppointment>(`/api/admin/appointments/${id}/cancel`, { method: "PATCH" });

export const getArsProviders = () => request<ArsProvider[]>("/api/admin/insurance/providers?includeInactive=true");
export const saveArsProvider = (input: { id?: string; name: string }) =>
  request<ArsProvider>(input.id ? `/api/admin/insurance/providers/${input.id}` : "/api/admin/insurance/providers", {
    method: input.id ? "PUT" : "POST",
    body: JSON.stringify({ name: input.name }),
  });
export const setArsProviderActive = (id: string, isActive: boolean) =>
  request<ArsProvider>(`/api/admin/insurance/providers/${id}/active`, {
    method: "PATCH",
    body: JSON.stringify({ isActive }),
  });
export const getArsPlans = () => request<ArsPlan[]>("/api/admin/insurance/plans?includeInactive=true");
export const saveArsPlan = (input: {
  id?: string;
  arsProviderId: string;
  name: string;
  coveragePercentage: number;
  copay: number;
  requiresAuthorization: boolean;
}) => request<ArsPlan>(input.id ? `/api/admin/insurance/plans/${input.id}` : "/api/admin/insurance/plans", {
  method: input.id ? "PUT" : "POST",
  body: JSON.stringify(input),
});
export const setArsPlanActive = (id: string, isActive: boolean) =>
  request<ArsPlan>(`/api/admin/insurance/plans/${id}/active`, {
    method: "PATCH",
    body: JSON.stringify({ isActive }),
  });
export const savePatientInsurance = (patientUserId: string, input: {
  arsPlanId: string;
  affiliateNumber: string;
  membershipStatus: string;
  authorizationStatus: string;
}) => request<PatientInsurance>(`/api/admin/insurance/patients/${encodeURIComponent(patientUserId)}`, {
  method: "PUT",
  body: JSON.stringify(input),
});

export type { Appointment };
