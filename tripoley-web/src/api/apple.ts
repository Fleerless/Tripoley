const CLIENT_ID = import.meta.env.VITE_APPLE_CLIENT_ID as string | undefined;
const REDIRECT_URI = import.meta.env.VITE_APPLE_REDIRECT_URI as string | undefined;
const APPLE_SRC =
  "https://appleid.cdn-apple.com/appleauth/static/jsapi/appleid/1/en_US/appleid.auth.js";

interface AppleSignInResponse {
  authorization?: { id_token?: string };
  user?: { name?: { firstName?: string; lastName?: string } };
}

interface AppleIdApi {
  auth: {
    init(config: {
      clientId: string;
      scope: string;
      redirectURI: string;
      usePopup: boolean;
    }): void;
    signIn(): Promise<AppleSignInResponse>;
  };
}

function appleApi(): AppleIdApi | undefined {
  return (window as unknown as { AppleID?: AppleIdApi }).AppleID;
}

export function appleConfigured(): boolean {
  return (
    typeof CLIENT_ID === "string" &&
    CLIENT_ID.length > 0 &&
    typeof REDIRECT_URI === "string" &&
    REDIRECT_URI.length > 0
  );
}

let loader: Promise<void> | null = null;

function loadAppleScript(): Promise<void> {
  if (appleApi()) return Promise.resolve();
  loader ??= new Promise<void>((resolve, reject) => {
    const script = document.createElement("script");
    script.src = APPLE_SRC;
    script.async = true;
    script.defer = true;
    script.onload = () => resolve();
    script.onerror = () => {
      loader = null;
      reject(new Error("Could not load Apple sign-in."));
    };
    document.head.appendChild(script);
  });
  return loader;
}

export interface AppleCredential {
  idToken: string;
  name: string;
}

const CANCELLATION_CODES = new Set([
  "popup_closed_by_user",
  "user_cancelled_authorize",
  "user_trigger_new_signin_flow",
]);

function appleErrorCode(rejection: unknown): string | undefined {
  if (rejection && typeof rejection === "object" && "error" in rejection) {
    const code = (rejection as { error?: unknown }).error;
    if (typeof code === "string") return code;
  }
  return undefined;
}

export async function signInWithApple(): Promise<AppleCredential | null> {
  if (!CLIENT_ID || !REDIRECT_URI) throw new Error("Apple sign-in is not configured.");
  await loadAppleScript();
  const api = appleApi();
  if (!api) throw new Error("Apple sign-in failed to initialize.");

  api.auth.init({ clientId: CLIENT_ID, scope: "name email", redirectURI: REDIRECT_URI, usePopup: true });

  let response: AppleSignInResponse;
  try {
    response = await api.auth.signIn();
  } catch (rejection) {
    const code = appleErrorCode(rejection);
    if (code && CANCELLATION_CODES.has(code)) return null;
    throw new Error(code ? `Apple sign-in failed (${code}).` : "Apple sign-in failed.");
  }

  const idToken = response.authorization?.id_token;
  if (!idToken) throw new Error("Apple did not return a sign-in token.");

  const first = response.user?.name?.firstName ?? "";
  const last = response.user?.name?.lastName ?? "";
  return { idToken, name: `${first} ${last}`.trim() };
}
