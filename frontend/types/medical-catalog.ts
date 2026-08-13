export type Specialty = {
  id: string;
  name: string;
  isActive: boolean;
  doctorCount: number;
};

export type DoctorSpecialty = {
  id: string;
  name: string;
  isActive: boolean;
};

export type Doctor = {
  id: string;
  firstName: string;
  lastName: string;
  email: string;
  phoneNumber: string | null;
  isActive: boolean;
  specialties: DoctorSpecialty[];
};

export type CreateDoctorInput = {
  firstName: string;
  lastName: string;
  email: string;
  phoneNumber: string;
  password: string;
  confirmPassword: string;
  specialtyIds: string[];
};

export type UpdateDoctorInput = Omit<
  CreateDoctorInput,
  "password" | "confirmPassword"
>;

export type ApiProblem = {
  title?: string;
  detail?: string;
  errors?: Record<string, string[]>;
};
