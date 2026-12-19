import type { ProfileResponse, SessionResponse, UpdateProfileRequest } from "./contracts";
import { API_BASE, errorFor, getToken, saveToken } from "./session";

async function authorizedFetch(path: string, init: RequestInit = {}): Promise<Response> {
  const res = await fetch(`${API_BASE}${path}`, {
    ...init,
    headers: {
      ...init.headers,
      Authorization: `Bearer ${getToken()}`,
    },
  });
  if (!res.ok) throw await errorFor(res);
  return res;
}

export async function fetchProfile(): Promise<ProfileResponse> {
  const res = await authorizedFetch("/me/profile");
  return (await res.json()) as ProfileResponse;
}

export async function updateProfile(request: UpdateProfileRequest): Promise<void> {
  const res = await authorizedFetch("/me/profile", {
    method: "PUT",
    headers: { "Content-Type": "application/json" },
    body: JSON.stringify(request),
  });
  const { token } = (await res.json()) as SessionResponse;
  saveToken(token);
}
