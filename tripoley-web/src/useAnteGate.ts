import { useEffect, useRef, useState } from "react";
import type { AnteGateView, GameStateView } from "./api/contracts";

export function useAnteGate(
  gameState: GameStateView | null,
  mySeatIndex: number | null,
  anteFn: () => Promise<void>,
): { gate: AnteGateView | null; iOwe: boolean; anted: boolean; secondsLeft: number | null; ante: () => void } {
  const [anted, setAnted] = useState(false);
  const [secondsLeft, setSecondsLeft] = useState<number | null>(null);
  const dealRef = useRef(0);
  const deadlineRef = useRef<number | null>(null);

  useEffect(() => {
    if (!gameState) return;
    if (gameState.dealNumber !== dealRef.current) {
      dealRef.current = gameState.dealNumber;
      setAnted(false);
    }
  }, [gameState]);

  const gate = gameState?.phase === "AwaitingAntes" ? (gameState.anteGate ?? null) : null;
  const iOwe = gate !== null && mySeatIndex !== null && gate.seatsOwing.includes(mySeatIndex);

  const serverRemaining = gate?.secondsRemaining ?? null;
  const ticking = iOwe && !anted && serverRemaining !== null;
  useEffect(() => {
    if (!ticking) {
      deadlineRef.current = null;
      setSecondsLeft(null);
      return;
    }
    deadlineRef.current = Date.now() + serverRemaining! * 1000;

    const tick = () => setSecondsLeft(Math.ceil(Math.max(0, deadlineRef.current! - Date.now()) / 1000));
    tick();
    const id = setInterval(tick, 250);
    return () => clearInterval(id);
  }, [ticking, serverRemaining]);

  const ante = () => {
    setAnted(true);
    void anteFn();
  };

  return { gate, iOwe, anted, secondsLeft, ante };
}
