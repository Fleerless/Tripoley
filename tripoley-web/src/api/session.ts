import { signOutNative } from "../native/nativeAuth";
import { isNative } from "../native/platform";

export const HUB_URL =
  (import.meta.env.VITE_HUB_URL as string | undefined) ??
  "http://localhost:5106/hubs/gamehub";

export const API_BASE = HUB_URL.replace(/\/hubs\/.*$/, "");
const TOKEN_KEY = "tripoley.session.token";

export interface Identity {
  displayName: string;
  isGuest: boolean;
}

export interface OAuthSignInResult {
  needsUsername: boolean;
  token: string | null;
}

export function currentToken(): string | null {
  const stored = localStorage.getItem(TOKEN_KEY);
  return stored && !isExpired(stored) ? stored : null;
}

export function getToken(): string {
  const token = currentToken();
  if (!token) throw new Error("Not signed in.");
  return token;
}

export function saveToken(token: string): void {
  localStorage.setItem(TOKEN_KEY, token);
}

export function signOut(): void {
  localStorage.removeItem(TOKEN_KEY);
  if (isNative()) void signOutNative();
}

export function identityFromToken(): Identity | null {
  const token = currentToken();
  if (!token) return null;
  const claims = readClaims(token);
  if (!claims) return null;
  return {
    displayName: (claims.display_name as string | undefined) ?? "Player",
    isGuest: claims.account_type !== "account",
  };
}

export async function signInAsGuest(displayName: string): Promise<void> {
  const { token } = await postJson<{ token: string }>("/auth/guest", { displayName });
  localStorage.setItem(TOKEN_KEY, token);
}

export async function googleSignIn(idToken: string): Promise<OAuthSignInResult> {
  const result = await postJson<OAuthSignInResult>("/auth/google", { idToken });
  if (!result.needsUsername && result.token) localStorage.setItem(TOKEN_KEY, result.token);
  return result;
}

export async function googleCompleteUsername(idToken: string, username: string): Promise<void> {
  const { token } = await postJson<{ token: string }>("/auth/google/complete", { idToken, username });
  localStorage.setItem(TOKEN_KEY, token);
}

export async function appleSignIn(idToken: string): Promise<OAuthSignInResult> {
  const result = await postJson<OAuthSignInResult>("/auth/apple", { idToken });
  if (!result.needsUsername && result.token) localStorage.setItem(TOKEN_KEY, result.token);
  return result;
}

export async function appleCompleteUsername(idToken: string, username: string): Promise<void> {
  const { token } = await postJson<{ token: string }>("/auth/apple/complete", { idToken, username });
  localStorage.setItem(TOKEN_KEY, token);
}

export async function deleteAccount(): Promise<void> {
  await authorizedFetch("/me/account", { method: "DELETE" });
  signOut();
}

export async function authorizedFetch(path: string, init: RequestInit = {}): Promise<Response> {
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

async function postJson<T>(path: string, body: unknown): Promise<T> {
  const res = await fetch(`${API_BASE}${path}`, {
    method: "POST",
    headers: { "Content-Type": "application/json" },
    body: JSON.stringify(body),
  });
  if (!res.ok) throw await errorFor(res);
  return (await res.json()) as T;
}

export async function errorFor(res: Response): Promise<Error> {
  if (res.status === 401) return new Error("We couldn't verify that sign-in.");
  if (res.status === 409) return new Error("That username is taken.");
  try {
    const body = (await res.json()) as { error?: string };
    if (body.error) return new Error(body.error);
  } catch {
    // fall through to a generic message
  }
  return new Error(`Request failed (${res.status}).`);
}

function readClaims(token: string): Record<string, unknown> | null {
  try {
    const [, payload] = token.split(".");
    return JSON.parse(atob(payload.replace(/-/g, "+").replace(/_/g, "/"))) as Record<string, unknown>;
  } catch {
    return null;
  }
}

function isExpired(token: string): boolean {
  const claims = readClaims(token);
  const exp = claims?.exp as number | undefined;
  if (!exp) return true;
  return Date.now() >= exp * 1000 - 30_000;
}
