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

let audioContext: AudioContext | null = null;

function turnChimeContext(): AudioContext | null {
  const Ctx =
    window.AudioContext ?? (window as unknown as { webkitAudioContext?: typeof AudioContext }).webkitAudioContext;
  if (!Ctx) return null;
  audioContext ??= new Ctx();
  return audioContext;
}

export function playTurnChime(): void {
  const ctx = turnChimeContext();
  if (!ctx) return;
  if (ctx.state === "suspended") void ctx.resume();

  const notes = [660, 880];
  for (const [i, freq] of notes.entries()) {
    const osc = ctx.createOscillator();
    const gain = ctx.createGain();
    const start = ctx.currentTime + i * 0.12;
    osc.type = "sine";
    osc.frequency.value = freq;
    gain.gain.setValueAtTime(0.0001, start);
    gain.gain.exponentialRampToValueAtTime(0.25, start + 0.02);
    gain.gain.exponentialRampToValueAtTime(0.0001, start + 0.18);
    osc.connect(gain).connect(ctx.destination);
    osc.start(start);
    osc.stop(start + 0.2);
  }
}

export function useTurnSound(isMyTurn: boolean, muted: boolean): void {
  const previous = useRef(false);
  useEffect(() => {
    const became = isMyTurn && !previous.current;
    previous.current = isMyTurn;
    if (!became || muted) return;
    playTurnChime();
  }, [isMyTurn, muted]);
}
