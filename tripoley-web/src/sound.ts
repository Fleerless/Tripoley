import { useEffect, useRef, useState } from "react";
import type { GamePhase } from "./api/contracts";

const MUTE_KEY = "tripoley:muted";
const SHUFFLE_SRC = "/shuffle.mp3";

export function useMuted(): { muted: boolean; toggleMuted: () => void } {
  const [muted, setMuted] = useState(() => localStorage.getItem(MUTE_KEY) === "true");
  const toggleMuted = () =>
    setMuted((prev) => {
      const next = !prev;
      localStorage.setItem(MUTE_KEY, String(next));
      return next;
    });
  return { muted, toggleMuted };
}

export function useShuffleSound(phase: GamePhase | undefined, muted: boolean): void {
  const previous = useRef<GamePhase | undefined>(undefined);
  useEffect(() => {
    const entered = phase === "DealComplete" && previous.current !== "DealComplete";
    previous.current = phase;
    if (!entered || muted) return;

    const audio = new Audio(SHUFFLE_SRC);
    audio.volume = 0.5;
    void audio.play()?.catch(() => {});
  }, [phase, muted]);
}
