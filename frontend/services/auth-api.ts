import { apiBaseUrl } from "@/lib/config";
import type {
  ApiProblem,
  AuthenticatedUser,
  LoginInput,
  RegisterPatientInput,
  UserRole,
} from "@/types/auth";

export class AuthApiError extends Error {
  constructor(
    message: string,
    public readonly status: number,
    public readonly fieldErrors: Record<string, string[]> = {},
  ) {
    super(message);
  }
}

async function readProblem(response: Response, fallback: string) {
  let problem: ApiProblem = {};

  try {
    problem = (await response.json()) as ApiProblem;
  } catch {
    // Se utiliza el mensaje genérico definido por el consumidor.
  }

  throw new AuthApiError(
    problem.detail ?? problem.title ?? fallback,
    response.status,
    problem.errors ?? {},
  );
}

async function authFetch(path: string, init?: RequestInit) {
  return fetch(`${apiBaseUrl}${path}`, {
    ...init,
    credentials: "include",
    headers: {
      Accept: "application/json",
      ...(init?.body ? { "Content-Type": "application/json" } : {}),
      ...init?.headers,
    },
    cache: "no-store",
  });
}

export async function registerPatient(input: RegisterPatientInput) {
  const response = await authFetch("/api/auth/register", {
    method: "POST",
    body: JSON.stringify(input),
  });

  if (!response.ok) {
    await readProblem(response, "No fue posible crear la cuenta.");
  }
}

export async function login(input: LoginInput): Promise<AuthenticatedUser> {
  const response = await authFetch("/api/auth/login", {
    method: "POST",
    body: JSON.stringify(input),
  });

  if (!response.ok) {
    await readProblem(response, "No fue posible iniciar sesión.");
  }

  return (await response.json()) as AuthenticatedUser;
}

export async function getCurrentUser(): Promise<AuthenticatedUser> {
  const response = await authFetch("/api/auth/me");

  if (!response.ok) {
    await readProblem(response, "Tu sesión no está disponible.");
  }

  return (await response.json()) as AuthenticatedUser;
}

const rolePath: Record<UserRole, string> = {
  Paciente: "paciente",
  Medico: "medico",
  Recepcionista: "recepcionista",
  Administrador: "administrador",
};

export async function verifyRoleAccess(role: UserRole) {
  const response = await authFetch(`/api/access/${rolePath[role]}`);

  if (!response.ok) {
    await readProblem(response, "No tienes permiso para acceder a este espacio.");
  }
}

export async function logout() {
  const response = await authFetch("/api/auth/logout", {
    method: "POST",
  });

  if (!response.ok && response.status !== 401) {
    await readProblem(response, "No fue posible cerrar la sesión.");
  }
}