import { useEffect, useRef, useState } from "react";
import type { GameStateView, PokerShowdownView } from "./api/contracts";

export function usePokerShowdown(
  gameState: GameStateView | null,
  confirmPokerResult: () => Promise<void>,
): { showdown: PokerShowdownView | null; confirmed: boolean; confirm: () => void } {
  const [confirmed, setConfirmed] = useState(false);
  const dealRef = useRef(0);

  useEffect(() => {
    if (!gameState) return;
    if (gameState.dealNumber !== dealRef.current) {
      dealRef.current = gameState.dealNumber;
      setConfirmed(false);
    }
  }, [gameState]);

  const confirm = () => {
    setConfirmed(true);
    void confirmPokerResult();
  };

  return { showdown: gameState?.pokerShowdown ?? null, confirmed, confirm };
}
