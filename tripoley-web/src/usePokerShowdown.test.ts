import { act, renderHook } from "@testing-library/react";
import { describe, expect, it, vi } from "vitest";
import type { GameStateView, PokerShowdownView } from "./api/contracts";
import { usePokerShowdown } from "./usePokerShowdown";

const showdown: PokerShowdownView = {
  awards: [{ seatIndex: 0, chips: 2, category: "HighCard", hand: [] }],
  carryover: 1,
};

function state(dealNumber: number, pokerShowdown: PokerShowdownView | null): GameStateView {
  return { phase: "PokerInProgress", dealNumber, pokerShowdown } as unknown as GameStateView;
}

describe("usePokerShowdown", () => {
  it("surfaces the showdown payload from game state", () => {
    const { result } = renderHook(() => usePokerShowdown(state(1, showdown), vi.fn()));

    expect(result.current.showdown).toEqual(showdown);
    expect(result.current.confirmed).toBe(false);
  });

  it("returns a null showdown when there is no game state", () => {
    const { result } = renderHook(() => usePokerShowdown(null, vi.fn()));

    expect(result.current.showdown).toBeNull();
  });

  it("confirm invokes the callback and flips the confirmed flag", () => {
    const confirmFn = vi.fn().mockResolvedValue(undefined);
    const { result } = renderHook(() => usePokerShowdown(state(1, showdown), confirmFn));

    act(() => result.current.confirm());

    expect(confirmFn).toHaveBeenCalledOnce();
    expect(result.current.confirmed).toBe(true);
  });

  it("resets the confirmed flag when a new deal arrives", () => {
    const { result, rerender } = renderHook(({ gs }) => usePokerShowdown(gs, vi.fn()), {
      initialProps: { gs: state(1, showdown) },
    });
    act(() => result.current.confirm());
    expect(result.current.confirmed).toBe(true);

    rerender({ gs: state(2, showdown) });

    expect(result.current.confirmed).toBe(false);
  });
});
