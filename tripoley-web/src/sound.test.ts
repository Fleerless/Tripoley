import { act, renderHook } from "@testing-library/react";
import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";
import type { GamePhase } from "./api/contracts";
import { useMuted, useShuffleSound } from "./sound";

describe("useShuffleSound", () => {
  let play: ReturnType<typeof vi.fn>;

  beforeEach(() => {
    play = vi.fn(() => Promise.resolve());
    vi.stubGlobal(
      "Audio",
      class {
        volume = 0;
        play = play;
      },
    );
  });

  afterEach(() => vi.unstubAllGlobals());

  it("plays once on entering the DealComplete beat, not again on the same phase", () => {
    const { rerender } = renderHook(({ p }) => useShuffleSound(p, false), {
      initialProps: { p: "MichiganRummyInProgress" as GamePhase },
    });
    expect(play).not.toHaveBeenCalled();

    rerender({ p: "DealComplete" as GamePhase });
    expect(play).toHaveBeenCalledTimes(1);

    rerender({ p: "DealComplete" as GamePhase });
    expect(play).toHaveBeenCalledTimes(1);
  });

  it("stays silent when muted", () => {
    const { rerender } = renderHook(({ p }) => useShuffleSound(p, true), {
      initialProps: { p: "WaitingForDeal" as GamePhase },
    });
    rerender({ p: "DealComplete" as GamePhase });
    expect(play).not.toHaveBeenCalled();
  });
});

describe("useMuted", () => {
  beforeEach(() => localStorage.clear());

  it("defaults to unmuted and persists a toggle", () => {
    const { result } = renderHook(() => useMuted());
    expect(result.current.muted).toBe(false);

    act(() => result.current.toggleMuted());
    expect(result.current.muted).toBe(true);
    expect(localStorage.getItem("tripoley:muted")).toBe("true");
  });

  it("reads the persisted mute on mount", () => {
    localStorage.setItem("tripoley:muted", "true");
    const { result } = renderHook(() => useMuted());
    expect(result.current.muted).toBe(true);
  });
});
