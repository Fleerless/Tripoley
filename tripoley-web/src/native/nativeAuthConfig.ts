export interface NativeAuthEnv {
  VITE_GOOGLE_WEB_CLIENT_ID?: string;
  VITE_GOOGLE_IOS_CLIENT_ID?: string;
  VITE_APPLE_NATIVE_CLIENT_ID?: string;
}

export interface NativeAuthConfig {
  googleWebClientId?: string;
  googleIosClientId?: string;
  appleNativeClientId?: string;
}

function clean(value: string | undefined): string | undefined {
  const trimmed = value?.trim();
  return trimmed ? trimmed : undefined;
}

export function readNativeAuthConfig(env: NativeAuthEnv): NativeAuthConfig {
  return {
    googleWebClientId: clean(env.VITE_GOOGLE_WEB_CLIENT_ID),
    googleIosClientId: clean(env.VITE_GOOGLE_IOS_CLIENT_ID),
    appleNativeClientId: clean(env.VITE_APPLE_NATIVE_CLIENT_ID),
  };
}

export function nativeGoogleConfigured(env: NativeAuthEnv): boolean {
  const config = readNativeAuthConfig(env);
  return config.googleWebClientId !== undefined || config.googleIosClientId !== undefined;
}

export function nativeAppleConfigured(env: NativeAuthEnv): boolean {
  return readNativeAuthConfig(env).appleNativeClientId !== undefined;
}
