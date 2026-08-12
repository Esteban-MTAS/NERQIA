const defaultApiUrl = "http://localhost:5080";

export const apiBaseUrl =
  process.env.NEXT_PUBLIC_API_URL?.replace(/\/$/, "") ?? defaultApiUrl;
