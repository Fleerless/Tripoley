import { useCallback, useState } from "react";
import { identityFromToken, signOut as clearSession, type Identity } from "./api/session";

export interface SessionState {
  identity: Identity | null;
  refresh: () => void;
  signOut: () => void;
}

export function useSession(): SessionState {
  const [identity, setIdentity] = useState<Identity | null>(() => identityFromToken());

  const refresh = useCallback(() => setIdentity(identityFromToken()), []);

  const signOut = useCallback(() => {
    clearSession();
    setIdentity(null);
  }, []);

  return { identity, refresh, signOut };
}
