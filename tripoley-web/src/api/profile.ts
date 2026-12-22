import type { ProfileResponse, SessionResponse, UpdateProfileRequest } from "./contracts";
import { authorizedFetch, saveToken } from "./session";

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
