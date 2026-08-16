import type { AppointmentStatus, BookingDoctor, BookingSpecialty, AvailabilitySlot } from "@/types/appointments";
import type { UserRole } from "@/types/auth";

export type ReceptionAppointment = {
  id: string;
  patientUserId: string;
  patientName: string;
  patientEmail: string;
  patientPhone?: string | null;
  doctorId: string;
  doctorName: string;
  specialtyId: string;
  specialtyName: string;
  startsAt: string;
  endsAt: string;
  status: AppointmentStatus;
};

export type RescheduleInput = {
  doctorId: string;
  specialtyId: string;
  availabilityId: string;
};

export type ClinicalHistoryItem = {
  consultationId: string;
  appointmentId: string;
  patientName: string;
  doctorName: string;
  specialtyName: string;
  appointmentStartsAt: string;
  diagnosis: string;
  observations: string;
  instructions: string;
  completedAt: string;
};

export type CompleteConsultationInput = {
  diagnosis: string;
  observations: string;
  instructions: string;
};

export type ArsProvider = {
  id: string;
  name: string;
  isActive: boolean;
};

export type ArsPlan = {
  id: string;
  arsProviderId: string;
  arsProviderName: string;
  name: string;
  coveragePercentage: number;
  copay: number;
  requiresAuthorization: boolean;
  isActive: boolean;
  coverageSummary: string | null;
  sourceUrl: string | null;
  verifiedAt: string | null;
};

export type ArsPlanCoverage = {
  id: string;
  category: string;
  serviceName: string;
  coverageText: string;
  coveragePercentage: number | null;
  limitAmount: number | null;
  limitUnit: string | null;
  requiresAuthorization: boolean | null;
  sourceUrl: string;
  verifiedAt: string;
  sourceTag: string;
};

export type PatientInsurance = {
  id: string;
  patientUserId: string;
  patientName: string;
  arsName: string;
  planName: string;
  affiliateNumber: string;
  membershipStatus: string;
  coveragePercentage: number;
  copay: number;
  authorizationStatus: string;
  coverageSummary: string | null;
  sourceUrl: string | null;
  verifiedAt: string | null;
  coverages: ArsPlanCoverage[];
};

export type AdminDashboard = {
  activePatients: number;
  activeDoctors: number;
  activeSpecialties: number;
  todayAppointments: number;
  activeUsers: number;
  activeArsPlans: number;
};

export type AdminUser = {
  id: string;
  firstName: string;
  lastName: string;
  email: string;
  phoneNumber?: string | null;
  role: UserRole;
  isActive: boolean;
};

export type CreateStaffUserInput = {
  firstName: string;
  lastName: string;
  email: string;
  phoneNumber?: string;
  password: string;
  role: Extract<UserRole, "Recepcionista" | "Administrador">;
};

export type UpdateAdminUserInput = {
  firstName: string;
  lastName: string;
  email: string;
  phoneNumber?: string;
  role: UserRole;
};


export type ReceptionBookingCatalog = {
  specialties: BookingSpecialty[];
  doctors: BookingDoctor[];
  slots: AvailabilitySlot[];
};
