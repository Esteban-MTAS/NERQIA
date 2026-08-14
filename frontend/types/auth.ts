export type UserRole = "Paciente" | "Medico" | "Recepcionista" | "Administrador";

export type AuthenticatedUser = {
  id: string;
  firstName: string;
  lastName: string;
  email: string;
  role: UserRole;
};

export type RegisterPatientInput = {
  firstName: string;
  lastName: string;
  email: string;
  phoneNumber?: string;
  password: string;
  confirmPassword: string;
};

export type LoginInput = {
  email: string;
  password: string;
};

export type ApiProblem = {
  title?: string;
  detail?: string;
  errors?: Record<string, string[]>;
};
