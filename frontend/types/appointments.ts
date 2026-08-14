export type AppointmentStatus =
  | "Programada"
  | "Presente"
  | "En consulta"
  | "Completada"
  | "Cancelada"
  | "No asistió";

export type BookingSpecialty = {
  id: string;
  name: string;
};

export type BookingDoctor = {
  id: string;
  firstName: string;
  lastName: string;
  specialties: BookingSpecialty[];
};

export type AvailabilitySlot = {
  id: string;
  doctorId: string;
  startsAt: string;
  endsAt: string;
};

export type Appointment = {
  id: string;
  patientUserId: string;
  doctorId: string;
  doctorName: string;
  patientName: string;
  specialtyId: string;
  specialtyName: string;
  startsAt: string;
  endsAt: string;
  status: AppointmentStatus;
  cancelledAt?: string | null;
};

export type CreateAppointmentInput = {
  doctorId: string;
  specialtyId: string;
  availabilityId: string;
};

export type CreateAvailabilityInput = {
  startsAt: string;
  endsAt: string;
};
