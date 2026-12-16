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

describe("useTurnSound", () => {
  let createOscillator: ReturnType<typeof vi.fn>;
  let useTurnSound: (isMyTurn: boolean, muted: boolean) => void;

  beforeEach(async () => {
    vi.resetModules();
    createOscillator = vi.fn(() => ({
      type: "",
      frequency: { value: 0 },
      connect: vi.fn((node: unknown) => node),
      start: vi.fn(),
      stop: vi.fn(),
    }));
    vi.stubGlobal(
      "AudioContext",
      class {
        state = "running";
        currentTime = 0;
        destination = {};
        createOscillator = createOscillator;
        createGain = () => ({
          gain: { setValueAtTime: vi.fn(), exponentialRampToValueAtTime: vi.fn() },
          connect: vi.fn(),
        });
        resume = vi.fn();
      },
    );
    ({ useTurnSound } = await import("./sound"));
  });

  afterEach(() => vi.unstubAllGlobals());

  it("chimes once on the rising edge of the player's turn, not again while it holds", () => {
    const { rerender } = renderHook(({ t }) => useTurnSound(t, false), {
      initialProps: { t: false },
    });
    expect(createOscillator).not.toHaveBeenCalled();

    rerender({ t: true });
    const afterTurn = createOscillator.mock.calls.length;
    expect(afterTurn).toBeGreaterThan(0);

    rerender({ t: true });
    expect(createOscillator.mock.calls.length).toBe(afterTurn);
  });

  it("stays silent when muted", () => {
    const { rerender } = renderHook(({ t }) => useTurnSound(t, true), {
      initialProps: { t: false },
    });
    rerender({ t: true });
    expect(createOscillator).not.toHaveBeenCalled();
  });

  it("chimes again when the turn comes back around", () => {
    const { rerender } = renderHook(({ t }) => useTurnSound(t, false), {
      initialProps: { t: true },
    });
    const first = createOscillator.mock.calls.length;

    rerender({ t: false });
    rerender({ t: true });
    expect(createOscillator.mock.calls.length).toBeGreaterThan(first);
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
