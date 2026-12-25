import { act, renderHook } from "@testing-library/react";
import { describe, expect, it } from "vitest";
import type { GameStateView, PokerActionType, PokerStateView } from "./api/contracts";
import { refillReason, useRefillPrompt, type RefillReason } from "./useRefillPrompt";

function state(overrides: Partial<GameStateView> = {}, chips = 100): GameStateView {
  return {
    phase: "MichiganRummyInProgress",
    dealNumber: 1,
    seats: [
      { seatIndex: 0, name: "Alice", chipCount: chips, cardsRemaining: 5, presence: "Active", isBot: false },
      { seatIndex: 1, name: "Bob", chipCount: 100, cardsRemaining: 5, presence: "Active", isBot: false },
    ],
    poker: null,
    anteGate: null,
    ...overrides,
  } as unknown as GameStateView;
}

function betting(currentBet: number, committed = 0): PokerStateView {
  return {
    phase: "Betting",
    pot: 10,
    currentBet,
    betLimit: 10,
    currentActorSeatIndex: 0,
    seats: [
      { seatIndex: 0, committed, folded: false, hasSelected: true },
      { seatIndex: 1, committed: currentBet, folded: false, hasSelected: true },
    ],
  };
}

describe("refillReason", () => {
  it("asks to refill when the viewer cannot afford the ante they owe", () => {
    const gs = state({ phase: "AwaitingAntes", anteGate: { cost: 9, seatsOwing: [0, 1], secondsRemaining: 30 } }, 4);

    expect(refillReason(gs, 0, [])).toBe("ante");
  });

  it("does not ask when the viewer can afford the ante", () => {
    const gs = state({ phase: "AwaitingAntes", anteGate: { cost: 9, seatsOwing: [0, 1], secondsRemaining: 30 } });

    expect(refillReason(gs, 0, [])).toBeNull();
  });

  it("asks to refill at poker only when the viewer cannot call", () => {
    const folded: PokerActionType[] = ["Fold"];
    const callable: PokerActionType[] = ["Call", "Fold"];
    const gs = state({ phase: "PokerInProgress", poker: betting(10) }, 6);

    expect(refillReason(gs, 0, folded)).toBe("poker");
    expect(refillReason(gs, 0, callable)).toBeNull();
  });

  it("asks to refill when the viewer is out of chips mid-game, but not once the game is over", () => {
    expect(refillReason(state({}, 0), 0, [])).toBe("broke");
    expect(refillReason(state({ phase: "GameComplete" }, 0), 0, [])).toBeNull();
  });

  it("stays quiet for spectators and healthy stacks", () => {
    expect(refillReason(state({}, 0), null, [])).toBeNull();
    expect(refillReason(state(), 0, [])).toBeNull();
    expect(refillReason(null, 0, [])).toBeNull();
  });
});

describe("useRefillPrompt", () => {
  function setup(initial: RefillReason | null) {
    return renderHook(({ reason }) => useRefillPrompt(reason), { initialProps: { reason: initial } });
  }

  it("opens when a reason appears and stays closed once dismissed for that reason", () => {
    const { result, rerender } = setup(null);
    expect(result.current.open).toBe(false);

    rerender({ reason: "ante" });
    expect(result.current.open).toBe(true);

    act(() => result.current.close());
    expect(result.current.open).toBe(false);
  });

  it("prompts again for a new occurrence after the reason has cleared", () => {
    const { result, rerender } = setup("ante");
    act(() => result.current.close());

    rerender({ reason: null });
    rerender({ reason: "ante" });

    expect(result.current.open).toBe(true);
  });

  it("prompts again when the reason changes to a different one", () => {
    const { result, rerender } = setup("broke");
    act(() => result.current.close());

    rerender({ reason: "poker" });

    expect(result.current.open).toBe(true);
  });

  it("opens on request without a reason and closes again", () => {
    const { result } = setup(null);

    act(() => result.current.show());
    expect(result.current.open).toBe(true);

    act(() => result.current.close());
    expect(result.current.open).toBe(false);
  });
});
