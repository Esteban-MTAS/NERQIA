import { apiBaseUrl } from "@/lib/config";
import type { ApiProblem } from "@/types/auth";
import type {
  Appointment,
  AvailabilitySlot,
  BookingDoctor,
  BookingSpecialty,
  CreateAppointmentInput,
  CreateAvailabilityInput,
} from "@/types/appointments";

export class AppointmentApiError extends Error {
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
      // A generic message is used below when the response has no JSON body.
    }
    throw new AppointmentApiError(
      problem.detail ?? problem.title ?? "No fue posible completar la operación.",
      response.status,
      problem.errors ?? {},
    );
  }

  return (await response.json()) as T;
}

export const getBookingSpecialties = () =>
  request<BookingSpecialty[]>("/api/patient/booking/specialties");

export const getBookingDoctors = (specialtyId: string) =>
  request<BookingDoctor[]>(
    `/api/patient/booking/doctors?specialtyId=${encodeURIComponent(specialtyId)}`,
  );

export const getAvailableSlots = (doctorId: string, date: string) =>
  request<AvailabilitySlot[]>(
    `/api/patient/booking/availability?doctorId=${encodeURIComponent(doctorId)}&date=${encodeURIComponent(date)}`,
  );

export const bookAppointment = (input: CreateAppointmentInput) =>
  request<Appointment>("/api/patient/appointments", {
    method: "POST",
    body: JSON.stringify(input),
  });

export const getPatientAppointments = () =>
  request<Appointment[]>("/api/patient/appointments");

export const cancelAppointment = (appointmentId: string) =>
  request<Appointment>(`/api/patient/appointments/${appointmentId}/cancel`, {
    method: "PATCH",
  });

export const getDoctorAgenda = (date?: string) =>
  request<Appointment[]>(
    `/api/doctor/agenda${date ? `?date=${encodeURIComponent(date)}` : ""}`,
  );

export const getDoctorAvailability = (date?: string) =>
  request<AvailabilitySlot[]>(
    `/api/doctor/availability${date ? `?date=${encodeURIComponent(date)}` : ""}`,
  );

export const createDoctorAvailability = (input: CreateAvailabilityInput) =>
  request<AvailabilitySlot>("/api/doctor/availability", {
    method: "POST",
    body: JSON.stringify(input),
  });
