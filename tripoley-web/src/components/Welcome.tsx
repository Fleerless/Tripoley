import { useEffect, useRef, useState } from "react";
import {
  appleCompleteUsername,
  appleSignIn,
  googleCompleteUsername,
  googleSignIn,
  signInAsGuest,
} from "../api/session";
import { googleConfigured, googleDisplayName, renderGoogleButton } from "../api/google";
import { type AppleCredential, appleConfigured, signInWithApple } from "../api/apple";
import { activePlatform, features } from "../native/features";
import { signInWithAppleNative, signInWithGoogleNative } from "../native/nativeAuth";
import { nativeAppleConfigured, nativeGoogleConfigured } from "../native/nativeAuthConfig";

type Mode = "choose" | "guest" | "username";
type Provider = "google" | "apple";

export function Welcome({ onSignedIn }: { onSignedIn: () => void }) {
  const [mode, setMode] = useState<Mode>("choose");
  const [guestName, setGuestName] = useState("");
  const [username, setUsername] = useState("");
  const [idToken, setIdToken] = useState<string | null>(null);
  const [provider, setProvider] = useState<Provider>("google");
  const [error, setError] = useState<string | null>(null);
  const [busy, setBusy] = useState(false);
  const googleSlot = useRef<HTMLDivElement>(null);
  const native = activePlatform() === "native";
  const nativeGoogle = nativeGoogleConfigured(import.meta.env);
  const nativeApple = nativeAppleConfigured(import.meta.env);
  const showSocial = features().socialAuth && (!native || nativeGoogle || nativeApple);

  async function run(action: () => Promise<void>) {
    setBusy(true);
    setError(null);
    try {
      await action();
    } catch (e) {
      setError(e instanceof Error ? e.message : String(e));
    } finally {
      setBusy(false);
    }
  }

  async function completeGoogle(credential: string) {
    const result = await googleSignIn(credential);
    if (result.needsUsername) {
      setIdToken(credential);
      setProvider("google");
      setUsername(googleDisplayName(credential));
      setMode("username");
    } else {
      onSignedIn();
    }
  }

  async function completeApple(credential: AppleCredential | null) {
    if (!credential) return;
    const result = await appleSignIn(credential.idToken);
    if (result.needsUsername) {
      setIdToken(credential.idToken);
      setProvider("apple");
      setUsername(credential.name);
      setMode("username");
    } else {
      onSignedIn();
    }
  }

  function handleCredential(credential: string) {
    void run(() => completeGoogle(credential));
  }

  const continueWithGoogle = () =>
    run(async () => {
      const credential = await signInWithGoogleNative();
      if (credential) await completeGoogle(credential);
    });

  const continueWithApple = () =>
    run(async () => {
      const credential = native ? await signInWithAppleNative() : await signInWithApple();
      await completeApple(credential);
    });

  useEffect(() => {
    if (native || mode !== "choose" || !googleConfigured() || !googleSlot.current) return;
    void renderGoogleButton(googleSlot.current, handleCredential).catch((e: unknown) =>
      setError(e instanceof Error ? e.message : String(e)),
    );
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [mode]);

  const continueAsGuest = () =>
    run(async () => {
      if (guestName.trim().length === 0) {
        setError("Enter a name first.");
        return;
      }
      await signInAsGuest(guestName.trim());
      onSignedIn();
    });

  const confirmUsername = () =>
    run(async () => {
      if (!idToken) return;
      if (provider === "apple") await appleCompleteUsername(idToken, username.trim());
      else await googleCompleteUsername(idToken, username.trim());
      onSignedIn();
    });

  return (
    <div className="screen">
      <div className="panel welcome">
        <h3>Welcome</h3>

        {mode === "choose" && (
          <>
            <p className="muted">
              {showSocial
                ? "Sign in to keep your chips, or play a quick game as a guest."
                : "Play a quick game as a guest."}
            </p>
            {showSocial && (
              <>
                {native ? (
                  <>
                    {nativeGoogle && (
                      <button className="btn-google" onClick={() => void continueWithGoogle()} disabled={busy}>
                        Sign in with Google
                      </button>
                    )}
                    {nativeApple && (
                      <button className="btn-apple" onClick={() => void continueWithApple()} disabled={busy}>
                        Sign in with Apple
                      </button>
                    )}
                  </>
                ) : (
                  <>
                    {googleConfigured() ? (
                      <div className="google-slot" ref={googleSlot} />
                    ) : (
                      <p className="muted">Google sign-in is not configured (set VITE_GOOGLE_CLIENT_ID).</p>
                    )}
                    {appleConfigured() && (
                      <button className="btn-apple" onClick={() => void continueWithApple()} disabled={busy}>
                        Sign in with Apple
                      </button>
                    )}
                  </>
                )}
                <div className="divider">or</div>
              </>
            )}
            <button className="btn-primary" onClick={() => setMode("guest")} disabled={busy}>
              continue as guest
            </button>
          </>
        )}

        {mode === "guest" && (
          <>
            <label className="field">
              <span className="field-label">your name</span>
              <input
                value={guestName}
                autoFocus
                onChange={(e) => setGuestName(e.target.value)}
                onKeyDown={(e) => e.key === "Enter" && void continueAsGuest()}
              />
            </label>
            <button className="btn-primary" onClick={() => void continueAsGuest()} disabled={busy}>
              play as guest
            </button>
            <button onClick={() => setMode("choose")} disabled={busy}>
              back
            </button>
          </>
        )}

        {mode === "username" && (
          <>
            <p className="muted">Pick a username. This is how other players will see you.</p>
            <label className="field">
              <span className="field-label">username</span>
              <input
                value={username}
                autoFocus
                onChange={(e) => setUsername(e.target.value)}
                onKeyDown={(e) => e.key === "Enter" && void confirmUsername()}
              />
            </label>
            <button className="btn-primary" onClick={() => void confirmUsername()} disabled={busy}>
              continue
            </button>
          </>
        )}

        {error && <span className="field-error">{error}</span>}

        <a className="link-btn" href="/how-to-play.html">
          new to Tripoley? how to play
        </a>
        <a className="link-btn" href="/privacy-policy.html">
          privacy policy
        </a>
      </div>
    </div>
  );
}
