const CLIENT_ID = import.meta.env.VITE_GOOGLE_CLIENT_ID as string | undefined;
const GIS_SRC = "https://accounts.google.com/gsi/client";

interface GoogleCredentialResponse {
  credential?: string;
}

interface GoogleIdApi {
  initialize(config: { client_id: string; callback: (response: GoogleCredentialResponse) => void }): void;
  renderButton(parent: HTMLElement, options: Record<string, unknown>): void;
}

function gis(): GoogleIdApi | undefined {
  return (window as unknown as { google?: { accounts?: { id?: GoogleIdApi } } }).google?.accounts?.id;
}

export function googleConfigured(): boolean {
  return typeof CLIENT_ID === "string" && CLIENT_ID.length > 0;
}

let loader: Promise<void> | null = null;

function loadGis(): Promise<void> {
  if (gis()) return Promise.resolve();
  loader ??= new Promise<void>((resolve, reject) => {
    const script = document.createElement("script");
    script.src = GIS_SRC;
    script.async = true;
    script.defer = true;
    script.onload = () => resolve();
    script.onerror = () => {
      loader = null;
      reject(new Error("Could not load Google sign-in."));
    };
    document.head.appendChild(script);
  });
  return loader;
}

export async function renderGoogleButton(
  container: HTMLElement,
  onCredential: (idToken: string) => void,
): Promise<void> {
  if (!CLIENT_ID) throw new Error("Google sign-in is not configured.");
  await loadGis();
  const api = gis();
  if (!api) throw new Error("Google sign-in failed to initialize.");

  api.initialize({
    client_id: CLIENT_ID,
    callback: (response) => {
      if (response.credential) onCredential(response.credential);
    },
  });
  api.renderButton(container, { theme: "filled_black", size: "large", shape: "pill", text: "signin_with" });
}

// The Google ID token is a JWT whose payload carries the user's display name; we
// read it client-side only to prefill the username step.
export function googleDisplayName(idToken: string): string {
  try {
    const [, payload] = idToken.split(".");
    const claims = JSON.parse(atob(payload.replace(/-/g, "+").replace(/_/g, "/"))) as { name?: string };
    return claims.name ?? "";
  } catch {
    return "";
  }
}
