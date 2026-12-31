import { render, screen } from "@testing-library/react";
import { describe, expect, it, vi } from "vitest";
import type { GameStateView, PokerStateView, SelfView } from "../api/contracts";
import type { Game } from "../useGame";
import { PokerPanel } from "./PokerPanel";

const seats = [
  { seatIndex: 0, name: "Alice", chipCount: 100, cardsRemaining: 13, presence: "Active" as const },
  { seatIndex: 1, name: "Bob", chipCount: 100, cardsRemaining: 13, presence: "Active" as const },
];

const pokerSeats = [
  { seatIndex: 0, committed: 0, folded: false, hasSelected: false },
  { seatIndex: 1, committed: 0, folded: false, hasSelected: false },
];

function gameState(poker: PokerStateView | null, extra: Partial<GameStateView> = {}): GameStateView {
  return {
    phase: poker ? "PokerInProgress" : "MichiganRummyInProgress",
    dealNumber: 1,
    seats,
    poker,
    pokerShowdown: null,
    ...extra,
  } as unknown as GameStateView;
}

function makeGame(gs: GameStateView | null, hand: SelfView | null): Game {
  return {
    connected: true,
    room: null,
    gameState: gs,
    hand,
    openRooms: [],
    error: null,
    createRoom: vi.fn(),
    joinRoom: vi.fn(),
    setReady: vi.fn(),
    startGame: vi.fn(),
    playCard: vi.fn(),
    selectPokerCards: vi.fn(),
    pokerAction: vi.fn(),
    confirmPokerResult: vi.fn(),
    leaveRoom: vi.fn(),
  } as unknown as Game;
}

const base: PokerStateView = {
  phase: "SelectingCards",
  pot: 2,
  currentBet: 0,
  betLimit: 10,
  currentActorSeatIndex: null,
  seats: pokerSeats,
};

const hand = {
  seatIndex: 1,
  hand: [{ suit: "Clubs", rank: "Two" }],
  legalPlays: [],
  pokerSelection: null,
  legalPokerActions: [],
} as unknown as SelfView;

const selection = { pickedCount: 0, onConfirm: vi.fn(), onClear: vi.fn() };

describe("PokerPanel", () => {
  it("renders the selection panel during card selection", () => {
    render(<PokerPanel game={makeGame(gameState(base), hand)} onRefill={vi.fn()} selection={selection} />);
    expect(screen.getByText(/Pick five cards/)).toBeInTheDocument();
  });

  it("renders the betting panel during betting", () => {
    const poker = { ...base, phase: "Betting" as const, currentActorSeatIndex: 1 };
    const acting = { ...hand, legalPokerActions: ["Check", "Bet", "Fold"] } as unknown as SelfView;
    render(<PokerPanel game={makeGame(gameState(poker), acting)} onRefill={vi.fn()} selection={selection} />);
    expect(screen.getByText("Pot 2")).toBeInTheDocument();
    expect(screen.getByRole("button", { name: "Check" })).toBeInTheDocument();
  });

  it("renders the showdown panel while the payload is present", () => {
    const poker = { ...base, phase: "AwaitingConfirmation" as const };
    const gs = gameState(poker, {
      pokerShowdown: { awards: [{ seatIndex: 0, chips: 2, category: "HighCard", hand: [] }], carryover: 1 },
    } as Partial<GameStateView>);
    render(<PokerPanel game={makeGame(gs, hand)} onRefill={vi.fn()} selection={selection} />);
    expect(screen.getByText("Showdown")).toBeInTheDocument();
  });

  it("renders nothing while awaiting confirmation without a payload", () => {
    const poker = { ...base, phase: "AwaitingConfirmation" as const };
    const { container } = render(
      <PokerPanel game={makeGame(gameState(poker), hand)} onRefill={vi.fn()} selection={selection} />,
    );
    expect(container).toBeEmptyDOMElement();
  });

  it("renders nothing outside the poker phase, or without poker state", () => {
    expect(
      render(<PokerPanel game={makeGame(gameState(null), null)} onRefill={vi.fn()} selection={selection} />).container,
    ).toBeEmptyDOMElement();
    expect(
      render(<PokerPanel game={makeGame(null, null)} onRefill={vi.fn()} selection={selection} />).container,
    ).toBeEmptyDOMElement();
  });
});
