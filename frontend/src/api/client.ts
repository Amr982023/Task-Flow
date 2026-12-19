import axios from "axios";
import { useAuthStore } from "@/stores/authStore";

export const api = axios.create({
  baseURL:
    (import.meta.env.VITE_API_URL as string | undefined) ??
    "https://localhost:60393",
  headers: { "Content-Type": "application/json" },
});

api.interceptors.request.use((config) => {
  const token = useAuthStore.getState().token;
  if (token) config.headers.Authorization = `Bearer ${token}`;
  return config;
});

api.interceptors.response.use(
  (response) => response,
  (error) => {
    // An expired or revoked token: drop the session, the router sends the user to the sign-in page.
    if (
      axios.isAxiosError(error) &&
      error.response?.status === 401 &&
      useAuthStore.getState().token
    ) {
      useAuthStore.getState().logout();
    }
    return Promise.reject(error);
  },
);

/** Header that makes a POST safe to retry: the server runs the operation once per key. */
export function idempotencyHeader(key?: string) {
  return key ? { headers: { "Idempotency-Key": key } } : undefined;
}
