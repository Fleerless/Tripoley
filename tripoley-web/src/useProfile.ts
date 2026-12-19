import { useCallback, useEffect, useState } from "react";
import type { ProfileResponse } from "./api/contracts";
import { fetchProfile, updateProfile } from "./api/profile";

export interface ProfileState {
  profile: ProfileResponse | null;
  loadError: string | null;
  saveError: string | null;
  saving: boolean;
  save: (username: string, avatarKey: string | null) => Promise<boolean>;
}

export function useProfile(onSessionChanged: () => void): ProfileState {
  const [profile, setProfile] = useState<ProfileResponse | null>(null);
  const [loadError, setLoadError] = useState<string | null>(null);
  const [saveError, setSaveError] = useState<string | null>(null);
  const [saving, setSaving] = useState(false);

  useEffect(() => {
    let cancelled = false;
    fetchProfile()
      .then((loaded) => {
        if (!cancelled) setProfile(loaded);
      })
      .catch((e: unknown) => {
        if (!cancelled) setLoadError(e instanceof Error ? e.message : String(e));
      });
    return () => {
      cancelled = true;
    };
  }, []);

  const save = useCallback(
    async (username: string, avatarKey: string | null) => {
      setSaving(true);
      setSaveError(null);
      try {
        await updateProfile({ username, avatarKey });
        setProfile(await fetchProfile());
        onSessionChanged();
        return true;
      } catch (e) {
        setSaveError(e instanceof Error ? e.message : String(e));
        return false;
      } finally {
        setSaving(false);
      }
    },
    [onSessionChanged],
  );

  return { profile, loadError, saveError, saving, save };
}
