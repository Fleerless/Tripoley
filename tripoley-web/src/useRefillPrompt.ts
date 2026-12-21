import { useCallback, useState } from "react";
import type { GameStateView, PokerActionType } from "./api/contracts";

export type RefillReason = "ante" | "poker" | "broke";

export function refillReason(
  gameState: GameStateView | null,
  mySeatIndex: number | null,
  legalPokerActions: PokerActionType[],
): RefillReason | null {
  if (!gameState || mySeatIndex === null || gameState.phase === "GameComplete") return null;
  const myChips = gameState.seats.find((s) => s.seatIndex === mySeatIndex)?.chipCount;
  if (myChips === undefined) return null;

  const gate = gameState.anteGate;
  if (gameState.phase === "AwaitingAntes" && gate?.seatsOwing.includes(mySeatIndex) && myChips < gate.cost) {
    return "ante";
  }

  const poker = gameState.poker;
  if (poker?.phase === "Betting" && poker.currentActorSeatIndex === mySeatIndex) {
    const committed = poker.seats.find((s) => s.seatIndex === mySeatIndex)?.committed ?? 0;
    if (poker.currentBet - committed > myChips && !legalPokerActions.includes("Call")) return "poker";
  }

  return myChips === 0 ? "broke" : null;
}

export function useRefillPrompt(reason: RefillReason | null) {
  const [dismissed, setDismissed] = useState<RefillReason | null>(null);
  const [requested, setRequested] = useState(false);

  if (reason === null && dismissed !== null) setDismissed(null);

  const open = requested || (reason !== null && reason !== dismissed);

  const show = useCallback(() => setRequested(true), []);
  const close = useCallback(() => {
    setRequested(false);
    setDismissed(reason);
  }, [reason]);

  return { open, show, close };
}
