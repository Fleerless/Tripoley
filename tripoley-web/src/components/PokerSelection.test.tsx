import { render, screen } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { describe, expect, it, vi } from "vitest";
import type { CardDto, PlayerSeatView, PokerSeatView } from "../api/contracts";
import { PokerSelection } from "./PokerSelection";

const tableSeats: PlayerSeatView[] = [
  { seatIndex: 0, name: "Alice", chipCount: 100, cardsRemaining: 13, presence: "Active" },
  { seatIndex: 1, name: "Bob", chipCount: 100, cardsRemaining: 13, presence: "Active" },
];

const hand: CardDto[] = [
  { suit: "Clubs", rank: "Two" },
  { suit: "Clubs", rank: "Three" },
  { suit: "Clubs", rank: "Four" },
  { suit: "Clubs", rank: "Five" },
  { suit: "Clubs", rank: "Six" },
  { suit: "Clubs", rank: "Seven" },
];

const unselected: PokerSeatView[] = [
  { seatIndex: 0, committed: 0, folded: false, hasSelected: false },
  { seatIndex: 1, committed: 0, folded: false, hasSelected: false },
];

describe("PokerSelection", () => {
  it("enables confirm only at exactly five cards and reports the chosen five", async () => {
    const onConfirm = vi.fn();
    render(
      <PokerSelection hand={hand} selection={null} seats={unselected} tableSeats={tableSeats} onConfirm={onConfirm} />,
    );

    const confirm = screen.getByRole("button", { name: "Confirm" });
    expect(confirm).toBeDisabled();

    for (const rank of ["2", "3", "4", "5", "6"]) {
      await userEvent.click(screen.getByText(rank));
    }
    expect(confirm).toBeEnabled();

    await userEvent.click(confirm);
    expect(onConfirm).toHaveBeenCalledOnce();
    expect(onConfirm.mock.calls[0][0]).toHaveLength(5);
  });

  it("deselects a card when tapped again", async () => {
    const onConfirm = vi.fn();
    render(
      <PokerSelection hand={hand} selection={null} seats={unselected} tableSeats={tableSeats} onConfirm={onConfirm} />,
    );

    await userEvent.click(screen.getByText("2"));
    await userEvent.click(screen.getByText("2"));
    expect(screen.getByText(/\(0\/5\)/)).toBeInTheDocument();
  });

  it("shows a waiting state naming who still has to choose", () => {
    const pending: PokerSeatView[] = [
      { seatIndex: 0, committed: 0, folded: false, hasSelected: true },
      { seatIndex: 1, committed: 0, folded: false, hasSelected: false },
    ];
    render(
      <PokerSelection
        hand={hand}
        selection={hand.slice(0, 5)}
        seats={pending}
        tableSeats={tableSeats}
        onConfirm={vi.fn()}
      />,
    );

    expect(screen.getByText(/Waiting for Bob/)).toBeInTheDocument();
  });
});
