import { render, screen } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { describe, expect, it, vi } from "vitest";
import type { AnteGateView, PlayerSeatView } from "../api/contracts";
import { AnteGate } from "./AnteGate";

const tableSeats: PlayerSeatView[] = [
  { seatIndex: 0, name: "Alice", chipCount: 100, cardsRemaining: 13, presence: "Active" },
  { seatIndex: 1, name: "Bob", chipCount: 100, cardsRemaining: 13, presence: "Active" },
];

const gate: AnteGateView = { cost: 9, seatsOwing: [0, 1] };

describe("AnteGate", () => {
  it("lets an owing player ante or leave", async () => {
    const onAnte = vi.fn();
    const onLeave = vi.fn();
    render(
      <AnteGate
        gate={gate}
        tableSeats={tableSeats}
        mySeatIndex={0}
        iOwe={true}
        anted={false}
        secondsLeft={null}
        myChips={100}
        onAnte={onAnte}
        onLeave={onLeave}
        onRefill={vi.fn()}
      />,
    );

    await userEvent.click(screen.getByRole("button", { name: "Ante 9" }));
    expect(onAnte).toHaveBeenCalledOnce();

    await userEvent.click(screen.getByRole("button", { name: "Leave game" }));
    expect(onLeave).toHaveBeenCalledOnce();
  });

  it("waits on the other player once this player has anted", () => {
    render(
      <AnteGate
        gate={gate}
        tableSeats={tableSeats}
        mySeatIndex={0}
        iOwe={true}
        anted={true}
        secondsLeft={null}
        myChips={100}
        onAnte={vi.fn()}
        onLeave={vi.fn()}
        onRefill={vi.fn()}
      />,
    );

    expect(screen.getByText("Waiting for Bob…")).toBeInTheDocument();
    expect(screen.queryByRole("button", { name: /Ante/ })).not.toBeInTheDocument();
  });

  it("shows the countdown only in the final ten seconds", () => {
    const { rerender } = render(
      <AnteGate
        gate={gate}
        tableSeats={tableSeats}
        mySeatIndex={0}
        iOwe={true}
        anted={false}
        secondsLeft={20}
        myChips={100}
        onAnte={vi.fn()}
        onLeave={vi.fn()}
        onRefill={vi.fn()}
      />,
    );
    expect(screen.queryByRole("timer")).not.toBeInTheDocument();

    rerender(
      <AnteGate
        gate={gate}
        tableSeats={tableSeats}
        mySeatIndex={0}
        iOwe={true}
        anted={false}
        secondsLeft={7}
        myChips={100}
        onAnte={vi.fn()}
        onLeave={vi.fn()}
        onRefill={vi.fn()}
      />,
    );
    expect(screen.getByRole("timer")).toHaveTextContent("7s to ante");
  });

  it("replaces the ante button with a refill prompt when the player is short", async () => {
    const onRefill = vi.fn();
    render(
      <AnteGate
        gate={gate}
        tableSeats={tableSeats}
        mySeatIndex={0}
        iOwe={true}
        anted={false}
        secondsLeft={20}
        myChips={4}
        onAnte={vi.fn()}
        onLeave={vi.fn()}
        onRefill={onRefill}
      />,
    );

    expect(screen.getByText("You need 5 more chips to ante.")).toBeInTheDocument();
    expect(screen.queryByRole("button", { name: /^Ante/ })).not.toBeInTheDocument();

    await userEvent.click(screen.getByRole("button", { name: "Refill chips" }));
    expect(onRefill).toHaveBeenCalledOnce();
  });
});
