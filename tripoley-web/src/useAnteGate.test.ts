import { act, renderHook } from "@testing-library/react";
import { afterEach, describe, expect, it, vi } from "vitest";
import type { AnteGateView, GameStateView } from "./api/contracts";
import { useAnteGate } from "./useAnteGate";

const gate: AnteGateView = { cost: 9, seatsOwing: [0, 1], secondsRemaining: 30 };

function state(
  phase: GameStateView["phase"],
  dealNumber: number,
  secondsRemaining = 30,
): GameStateView {
  const anteGate = phase === "AwaitingAntes" ? { ...gate, secondsRemaining } : null;
  return { phase, dealNumber, anteGate } as unknown as GameStateView;
}

afterEach(() => {
  vi.useRealTimers();
});

describe("useAnteGate", () => {
  it("exposes the gate and whether this seat owes an ante", () => {
    const { result } = renderHook(() => useAnteGate(state("AwaitingAntes", 1), 1, vi.fn()));

    expect(result.current.gate).toEqual(gate);
    expect(result.current.iOwe).toBe(true);
  });

  it("does not owe when this seat is not in the owing list", () => {
    const { result } = renderHook(() => useAnteGate(state("AwaitingAntes", 1), 2, vi.fn()));

    expect(result.current.iOwe).toBe(false);
  });

  it("returns no gate outside the AwaitingAntes phase", () => {
    const { result } = renderHook(() => useAnteGate(state("MichiganRummyInProgress", 1), 0, vi.fn()));

    expect(result.current.gate).toBeNull();
    expect(result.current.iOwe).toBe(false);
  });

  it("ante invokes the callback and flips the anted flag", () => {
    const anteFn = vi.fn().mockResolvedValue(undefined);
    const { result } = renderHook(() => useAnteGate(state("AwaitingAntes", 1), 0, anteFn));

    act(() => result.current.ante());

    expect(anteFn).toHaveBeenCalledOnce();
    expect(result.current.anted).toBe(true);
  });

  it("counts down from the ante timeout while this player still owes", () => {
    vi.useFakeTimers();
    const { result } = renderHook(() => useAnteGate(state("AwaitingAntes", 1), 0, vi.fn()));

    expect(result.current.secondsLeft).toBe(30);

    act(() => void vi.advanceTimersByTime(25_000));

    expect(result.current.secondsLeft).toBe(5);
  });

  it("stops the countdown once this player has anted", () => {
    vi.useFakeTimers();
    const { result } = renderHook(() => useAnteGate(state("AwaitingAntes", 1), 0, vi.fn()));

    act(() => result.current.ante());

    expect(result.current.secondsLeft).toBeNull();
  });

  it("resets the anted flag when a new deal arrives", () => {
    const { result, rerender } = renderHook(({ gs }) => useAnteGate(gs, 0, vi.fn()), {
      initialProps: { gs: state("AwaitingAntes", 1) },
    });
    act(() => result.current.ante());
    expect(result.current.anted).toBe(true);

    rerender({ gs: state("AwaitingAntes", 2) });

    expect(result.current.anted).toBe(false);
  });
});
