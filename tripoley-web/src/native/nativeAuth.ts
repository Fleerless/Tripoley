import { SocialLogin } from "@capgo/capacitor-social-login";
import type { AppleCredential } from "../api/apple";
import { type NativeAuthEnv, readNativeAuthConfig } from "./nativeAuthConfig";

const USER_CANCELLED = "USER_CANCELLED";

let ready: Promise<void> | null = null;

export function initNativeAuth(env: NativeAuthEnv = import.meta.env): Promise<void> {
  ready ??= (async () => {
    const config = readNativeAuthConfig(env);
    const options: Parameters<typeof SocialLogin.initialize>[0] = {};
    if (config.googleWebClientId || config.googleIosClientId) {
      options.google = { iOSClientId: config.googleIosClientId, webClientId: config.googleWebClientId };
    }
    if (config.appleNativeClientId) {
      options.apple = { redirectUrl: "" };
    }
    try {
      await SocialLogin.initialize(options);
    } catch (error) {
      ready = null;
      throw error;
    }
  })();
  return ready;
}

function isCancellation(error: unknown): boolean {
  return (
    typeof error === "object" &&
    error !== null &&
    "code" in error &&
    (error as { code?: unknown }).code === USER_CANCELLED
  );
}

export async function signInWithGoogleNative(): Promise<string | null> {
  await initNativeAuth();
  try {
    const { result } = await SocialLogin.login({ provider: "google", options: { scopes: ["profile", "email"] } });
    const idToken = "idToken" in result ? result.idToken : null;
    return idToken ?? null;
  } catch (error) {
    if (isCancellation(error)) return null;
    throw error;
  }
}

export async function signInWithAppleNative(): Promise<AppleCredential | null> {
  await initNativeAuth();
  try {
    const { result } = await SocialLogin.login({ provider: "apple", options: { scopes: ["name", "email"] } });
    if (!result.idToken) return null;
    const first = result.profile.givenName ?? "";
    const last = result.profile.familyName ?? "";
    return { idToken: result.idToken, name: `${first} ${last}`.trim() };
  } catch (error) {
    if (isCancellation(error)) return null;
    throw error;
  }
}

export async function signOutNative(env: NativeAuthEnv = import.meta.env): Promise<void> {
  const config = readNativeAuthConfig(env);
  if (config.googleWebClientId || config.googleIosClientId) {
    await SocialLogin.logout({ provider: "google" }).catch(() => {});
  }
  if (config.appleNativeClientId) {
    await SocialLogin.logout({ provider: "apple" }).catch(() => {});
  }
}
