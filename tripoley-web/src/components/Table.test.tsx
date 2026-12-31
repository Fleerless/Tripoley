import { render, screen } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { afterEach, describe, expect, it, vi } from "vitest";
import type { CardDto, GameStateView, PlayerSeatView, SelfView } from "../api/contracts";
import type { Game } from "../useGame";
import { Table } from "./Table";

function setViewport(isMobile: boolean) {
  window.matchMedia = vi.fn().mockImplementation((query: string) => ({
    matches: isMobile,
    media: query,
    onchange: null,
    addEventListener: () => {},
    removeEventListener: () => {},
    addListener: () => {},
    removeListener: () => {},
    dispatchEvent: () => false,
  })) as unknown as typeof window.matchMedia;
}

const seats: PlayerSeatView[] = [
  { seatIndex: 0, name: "Alice", chipCount: 9, cardsRemaining: 5, presence: "Away" },
  { seatIndex: 1, name: "Bob", chipCount: 9, cardsRemaining: 2, presence: "Active" },
];

const myHand: CardDto[] = [
  { suit: "Clubs", rank: "Three" },
  { suit: "Hearts", rank: "King" },
];

function makeGame(overrides: Partial<Game> = {}): Game {
  const gameState: GameStateView = {
    phase: "MichiganRummyInProgress",
    roundPhase: "RunInProgress",
    currentLeaderIndex: 1,
    currentTurnSeatIndex: 1,
    lastPlayedCard: { suit: "Spades", rank: "Ace" },
    nextCard: null,
    winnerIndex: null,
    pools: [{ type: "Kitty", chipCount: 7 }],
    seats,
  };
  const hand: SelfView = { seatIndex: 1, hand: myHand, legalPlays: [myHand[0]] };
  return {
    connected: true,
    room: null,
    gameState,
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
    ...overrides,
  };
}

afterEach(() => vi.restoreAllMocks());

describe("Table (poker)", () => {
  it("renders the poker selection panel during the poker phase", () => {
    setViewport(false);
    const game = makeGame();
    game.gameState = {
      ...game.gameState!,
      phase: "PokerInProgress",
      poker: {
        phase: "SelectingCards",
        pot: 2,
        currentBet: 0,
        betLimit: 10,
        currentActorSeatIndex: null,
        seats: [
          { seatIndex: 0, committed: 0, folded: false, hasSelected: false },
          { seatIndex: 1, committed: 0, folded: false, hasSelected: false },
        ],
      },
      pokerShowdown: null,
    } as GameStateView;
    game.hand = { seatIndex: 1, hand: myHand, legalPlays: [], pokerSelection: null, legalPokerActions: [] } as SelfView;

    render(<Table game={game} />);

    expect(screen.getByText(/Pick five cards/)).toBeInTheDocument();
  });

  it("selects and deselects cards directly in the hand row", async () => {
    setViewport(false);
    const game = makeGame();
    game.gameState = {
      ...game.gameState!,
      phase: "PokerInProgress",
      poker: {
        phase: "SelectingCards",
        pot: 2,
        currentBet: 0,
        betLimit: 10,
        currentActorSeatIndex: null,
        seats: [
          { seatIndex: 0, committed: 0, folded: false, hasSelected: false },
          { seatIndex: 1, committed: 0, folded: false, hasSelected: false },
        ],
      },
      pokerShowdown: null,
    } as GameStateView;
    game.hand = { seatIndex: 1, hand: myHand, legalPlays: [], pokerSelection: null, legalPokerActions: [] } as SelfView;

    render(<Table game={game} />);

    expect(screen.getByText(/\(0\/5\)/)).toBeInTheDocument();
    await userEvent.click(screen.getByText("3"));
    expect(screen.getByText(/\(1\/5\)/)).toBeInTheDocument();

    await userEvent.click(screen.getByRole("button", { name: "Deselect all" }));
    expect(screen.getByText(/\(0\/5\)/)).toBeInTheDocument();
  });
});

describe("Table (deal transition)", () => {
  it("plays the deal animation during the DealComplete beat", () => {
    setViewport(false);
    const game = makeGame();
    game.gameState = { ...game.gameState!, phase: "DealComplete", heartsAwards: null } as GameStateView;
    render(<Table game={game} />);
    expect(screen.getByText("New deal")).toBeInTheDocument();
  });

  it("reveals the hearts payouts during the HeartsInProgress beat", () => {
    setViewport(false);
    const game = makeGame();
    game.gameState = {
      ...game.gameState!,
      phase: "HeartsInProgress",
      heartsAwards: [
        { pool: "AceOfHearts", seatIndex: 0, chips: 2, cards: [{ suit: "Hearts", rank: "Ace" }] },
      ],
    } as GameStateView;
    render(<Table game={game} />);
    expect(screen.getAllByText("+2").length).toBeGreaterThan(0);
  });

  it("shows the Michigan recap during the MichiganComplete beat", () => {
    setViewport(false);
    const game = makeGame();
    game.gameState = {
      ...game.gameState!,
      phase: "MichiganComplete",
      michiganSummary: {
        winnerSeatIndex: 1,
        chipsWon: 12,
        payments: [{ seatIndex: 0, chips: 5 }],
      },
    } as GameStateView;
    render(<Table game={game} />);
    expect(screen.getByText("Round Over")).toBeInTheDocument();
    expect(screen.getByText("+12")).toBeInTheDocument();
    expect(screen.getByText("-5")).toBeInTheDocument();
  });
});

describe("Table (mobile)", () => {
  it("shows opponents in the strip and the self card, excluding self from opponents", () => {
    setViewport(true);
    render(<Table game={makeGame()} />);
    expect(screen.getByText("Alice")).toBeInTheDocument();
    expect(screen.getByText(/\(you\)/)).toBeInTheDocument();
  });

  it("plays a card when it is tapped", async () => {
    setViewport(true);
    const playCard = vi.fn();
    render(<Table game={makeGame({ playCard })} />);
    await userEvent.click(screen.getByText("3"));
    expect(playCard).toHaveBeenCalledWith({ suit: "Clubs", rank: "Three" });
  });

  it("renders without a self row when the viewer holds no seat", () => {
    setViewport(true);
    const hand: SelfView = { seatIndex: null, hand: [], legalPlays: [] };
    render(<Table game={makeGame({ hand })} />);
    expect(screen.getByText("Alice")).toBeInTheDocument();
    expect(screen.getByText("Bob")).toBeInTheDocument();
    expect(screen.queryByText(/\(you\)/)).not.toBeInTheDocument();
  });
});

describe("Table (desktop)", () => {
  it("renders the desktop mat with every seat", () => {
    setViewport(false);
    render(<Table game={makeGame()} />);
    expect(screen.getByText("Alice")).toBeInTheDocument();
    expect(screen.getByText(/Bob/)).toBeInTheDocument();
  });

  it("plays the self seat's card when clicked", async () => {
    setViewport(false);
    const playCard = vi.fn();
    render(<Table game={makeGame({ playCard })} />);
    expect(screen.getByText(/\(you\)/)).toBeInTheDocument();
    await userEvent.click(screen.getByText("3"));
    expect(playCard).toHaveBeenCalledWith({ suit: "Clubs", rank: "Three" });
  });

  it("renders safely with no game state or hand", () => {
    setViewport(false);
    render(<Table game={makeGame({ gameState: null, hand: null })} />);
    expect(screen.queryByText("Alice")).not.toBeInTheDocument();
  });

  it("marks a disconnected opponent as away", () => {
    setViewport(false);
    render(<Table game={makeGame()} />);
    expect(screen.getByText("away")).toBeInTheDocument();
  });

  it("marks a player who left as 'left'", () => {
    setViewport(false);
    const game = makeGame();
    game.gameState = {
      ...game.gameState!,
      seats: [
        { seatIndex: 0, name: "Alice", chipCount: 9, cardsRemaining: 0, presence: "Abandoned" },
        { seatIndex: 1, name: "Bob", chipCount: 9, cardsRemaining: 2, presence: "Active" },
      ],
    };
    render(<Table game={game} />);
    expect(screen.getByText("left")).toBeInTheDocument();
  });
});

describe("Table (turn banner)", () => {
  function pokerBetting(currentActorSeatIndex: number | null): GameStateView {
    const base = makeGame().gameState!;
    return {
      ...base,
      phase: "PokerInProgress",
      currentTurnSeatIndex: null,
      poker: {
        phase: "Betting",
        pot: 4,
        currentBet: 2,
        betLimit: 10,
        currentActorSeatIndex,
        seats: [
          { seatIndex: 0, committed: 2, folded: false, hasSelected: true },
          { seatIndex: 1, committed: 0, folded: false, hasSelected: true },
        ],
      },
      pokerShowdown: null,
    } as GameStateView;
  }

  const pokerHand: SelfView = {
    seatIndex: 1,
    hand: myHand,
    legalPlays: [],
    pokerSelection: null,
    legalPokerActions: ["Call", "Fold"],
  } as SelfView;

  it("announces your turn during the Michigan round", () => {
    setViewport(false);
    render(<Table game={makeGame()} />);
    expect(screen.getByRole("status")).toHaveTextContent("Your turn");
  });

  it("hides the turn banner during poker betting, even when you are the actor", () => {
    setViewport(false);
    render(<Table game={makeGame({ gameState: pokerBetting(1), hand: pokerHand })} />);
    expect(screen.queryByRole("status")).not.toBeInTheDocument();
  });

  it("stays quiet when another seat is the poker actor", () => {
    setViewport(false);
    render(<Table game={makeGame({ gameState: pokerBetting(0), hand: pokerHand })} />);
    expect(screen.queryByRole("status")).not.toBeInTheDocument();
  });
});

describe("Table (refill prompt)", () => {
  it("opens the refill dialog when the viewer has no chips left and stays closed once dismissed", async () => {
    setViewport(false);
    const game = makeGame();
    game.gameState = {
      ...game.gameState!,
      seats: [seats[0], { ...seats[1], chipCount: 0 }],
    };

    render(<Table game={game} />);
    expect(screen.getByRole("dialog", { name: /refill chips/i })).toBeInTheDocument();

    await userEvent.keyboard("{Escape}");
    expect(screen.queryByRole("dialog")).not.toBeInTheDocument();
  });

  it("does not open the dialog for a viewer with chips", () => {
    setViewport(false);

    render(<Table game={makeGame()} />);

    expect(screen.queryByRole("dialog")).not.toBeInTheDocument();
  });
});

