import { render, screen } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { describe, expect, it, vi } from "vitest";
import type { PlayerSeatView, PokerShowdownView } from "../api/contracts";
import { PokerShowdown } from "./PokerShowdown";

const tableSeats: PlayerSeatView[] = [
  { seatIndex: 0, name: "Alice", chipCount: 100, cardsRemaining: 13, presence: "Active" },
  { seatIndex: 1, name: "Bob", chipCount: 100, cardsRemaining: 13, presence: "Active" },
];

const showdown: PokerShowdownView = {
  awards: [
    {
      seatIndex: 0,
      chips: 8,
      category: "Pair",
      hand: [
        { suit: "Hearts", rank: "Ace" },
        { suit: "Clubs", rank: "King" },
      ],
    },
    {
      seatIndex: 1,
      chips: 0,
      category: "HighCard",
      hand: [
        { suit: "Spades", rank: "Two" },
        { suit: "Diamonds", rank: "Seven" },
      ],
    },
  ],
  carryover: 0,
};

describe("PokerShowdown", () => {
  it("reveals the hands, badges the winner, and continues", async () => {
    const onContinue = vi.fn();
    render(
      <PokerShowdown showdown={showdown} tableSeats={tableSeats} confirmed={false} onContinue={onContinue} />,
    );

    expect(screen.getByText("Alice")).toBeInTheDocument();
    expect(screen.getByText("Bob")).toBeInTheDocument();
    expect(screen.getByText("+8")).toBeInTheDocument();

    await userEvent.click(screen.getByRole("button", { name: "Continue" }));
    expect(onContinue).toHaveBeenCalledOnce();
  });

  it("labels the hand category and groups matching ranks together", () => {
    const fullHouse: PokerShowdownView = {
      awards: [
        {
          seatIndex: 0,
          chips: 8,
          category: "FullHouse",
          hand: [
            { suit: "Clubs", rank: "Four" },
            { suit: "Hearts", rank: "Nine" },
            { suit: "Spades", rank: "Four" },
            { suit: "Diamonds", rank: "Nine" },
            { suit: "Hearts", rank: "Four" },
          ],
        },
      ],
      carryover: 0,
    };
    const { container } = render(
      <PokerShowdown showdown={fullHouse} tableSeats={tableSeats} confirmed={false} onContinue={vi.fn()} />,
    );

    expect(screen.getByText("Full House")).toBeInTheDocument();

    const ranks = Array.from(container.querySelectorAll(".card-rank")).map((node) => node.textContent);
    expect(ranks).toEqual(["4", "4", "4", "9", "9"]);
  });

  it("waits after confirming and shows the tie carryover", () => {
    const tie: PokerShowdownView = { awards: showdown.awards, carryover: 1 };
    render(<PokerShowdown showdown={tie} tableSeats={tableSeats} confirmed={true} onContinue={vi.fn()} />);

    expect(screen.getByText("Waiting for others…")).toBeInTheDocument();
    expect(screen.getByText("Carried over: 1")).toBeInTheDocument();
    expect(screen.queryByRole("button", { name: "Continue" })).not.toBeInTheDocument();
  });
});
