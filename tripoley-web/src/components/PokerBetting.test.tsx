import { render, screen } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { describe, expect, it, vi } from "vitest";
import type { PlayerSeatView, PokerStateView } from "../api/contracts";
import { PokerBetting } from "./PokerBetting";

const tableSeats: PlayerSeatView[] = [
  { seatIndex: 0, name: "Alice", chipCount: 95, cardsRemaining: 13, presence: "Active" },
  { seatIndex: 1, name: "Bob", chipCount: 100, cardsRemaining: 13, presence: "Active" },
];

function poker(overrides: Partial<PokerStateView> = {}): PokerStateView {
  return {
    phase: "Betting",
    pot: 2,
    currentBet: 0,
    betLimit: 10,
    currentActorSeatIndex: 1,
    seats: [
      { seatIndex: 0, committed: 0, folded: false, hasSelected: true },
      { seatIndex: 1, committed: 0, folded: false, hasSelected: true },
    ],
    ...overrides,
  };
}

describe("PokerBetting", () => {
  it("shows the pot and a waiting state when it is not the viewer's turn", () => {
    render(
      <PokerBetting
        poker={poker()}
        tableSeats={tableSeats}
        mySeatIndex={0}
        myChips={95}
        legalActions={[]}
        onAction={vi.fn()}
        onRefill={vi.fn()}
      />,
    );

    expect(screen.getByText("Pot 2")).toBeInTheDocument();
    expect(screen.getByText(/Waiting for Bob/)).toBeInTheDocument();
  });

  it("checks, bets a clamped amount, and folds", async () => {
    const onAction = vi.fn();
    render(
      <PokerBetting
        poker={poker()}
        tableSeats={tableSeats}
        mySeatIndex={1}
        myChips={100}
        legalActions={["Check", "Bet", "Fold"]}
        onAction={onAction}
        onRefill={vi.fn()}
      />,
    );

    await userEvent.click(screen.getByRole("button", { name: "Check" }));
    expect(onAction).toHaveBeenCalledWith("Check", 0);

    await userEvent.click(screen.getByRole("button", { name: /^Bet/ }));
    expect(onAction).toHaveBeenCalledWith("Bet", 1);

    await userEvent.click(screen.getByRole("button", { name: "Fold" }));
    expect(onAction).toHaveBeenCalledWith("Fold", 0);
  });

  it("calls the outstanding amount when facing a bet", async () => {
    const onAction = vi.fn();
    const facing = poker({
      currentBet: 5,
      seats: [
        { seatIndex: 0, committed: 5, folded: false, hasSelected: true },
        { seatIndex: 1, committed: 0, folded: false, hasSelected: true },
      ],
    });
    render(
      <PokerBetting
        poker={facing}
        tableSeats={tableSeats}
        mySeatIndex={1}
        myChips={100}
        legalActions={["Call", "Raise", "Fold"]}
        onAction={onAction}
        onRefill={vi.fn()}
      />,
    );

    await userEvent.click(screen.getByRole("button", { name: "Call 5" }));
    expect(onAction).toHaveBeenCalledWith("Call", 0);
  });

  it("offers a refill when the viewer cannot afford to call", async () => {
    const onRefill = vi.fn();
    const facing = poker({
      currentBet: 5,
      seats: [
        { seatIndex: 0, committed: 5, folded: false, hasSelected: true },
        { seatIndex: 1, committed: 0, folded: false, hasSelected: true },
      ],
    });
    render(
      <PokerBetting
        poker={facing}
        tableSeats={tableSeats}
        mySeatIndex={1}
        myChips={3}
        legalActions={["Fold"]}
        onAction={vi.fn()}
        onRefill={onRefill}
      />,
    );

    await userEvent.click(screen.getByRole("button", { name: "Refill" }));
    expect(onRefill).toHaveBeenCalledOnce();
  });

  it("raises the amount with the stepper buttons", async () => {
    const onAction = vi.fn();
    render(
      <PokerBetting
        poker={poker()}
        tableSeats={tableSeats}
        mySeatIndex={1}
        myChips={100}
        legalActions={["Check", "Bet", "Fold"]}
        onAction={onAction}
        onRefill={vi.fn()}
      />,
    );

    expect(screen.getByRole("button", { name: "decrease amount" })).toBeDisabled();
    const increase = screen.getByRole("button", { name: "increase amount" });
    await userEvent.click(increase);
    await userEvent.click(increase);
    await userEvent.click(screen.getByRole("button", { name: /^Bet/ }));
    expect(onAction).toHaveBeenCalledWith("Bet", 3);
  });

  it("bets a typed amount and clamps it to the limit", async () => {
    const onAction = vi.fn();
    render(
      <PokerBetting
        poker={poker()}
        tableSeats={tableSeats}
        mySeatIndex={1}
        myChips={100}
        legalActions={["Check", "Bet", "Fold"]}
        onAction={onAction}
        onRefill={vi.fn()}
      />,
    );

    const input = screen.getByRole("spinbutton", { name: "amount" });
    await userEvent.clear(input);
    await userEvent.type(input, "7");
    await userEvent.click(screen.getByRole("button", { name: /^Bet/ }));
    expect(onAction).toHaveBeenCalledWith("Bet", 7);

    await userEvent.clear(input);
    await userEvent.type(input, "50");
    await userEvent.click(screen.getByRole("button", { name: /^Bet/ }));
    expect(onAction).toHaveBeenCalledWith("Bet", 10);
  });

  it("hides the refill button when the viewer can call", () => {
    render(
      <PokerBetting
        poker={poker()}
        tableSeats={tableSeats}
        mySeatIndex={1}
        myChips={5}
        legalActions={["Call", "Fold"]}
        onAction={vi.fn()}
        onRefill={vi.fn()}
      />,
    );

    expect(screen.queryByRole("button", { name: "Refill" })).not.toBeInTheDocument();
  });
});
