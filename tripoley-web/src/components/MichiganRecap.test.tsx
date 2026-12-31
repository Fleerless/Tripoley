import { render, screen } from "@testing-library/react";
import { describe, expect, it } from "vitest";
import type { MichiganSummaryView, PlayerSeatView } from "../api/contracts";
import { MichiganRecap } from "./MichiganRecap";

const seats = [
  { seatIndex: 0, name: "Alice", chipCount: 100, cardsRemaining: 0, presence: "Active" as const },
  { seatIndex: 1, name: "Bob", chipCount: 95, cardsRemaining: 0, presence: "Active" as const },
  { seatIndex: 2, name: "Cy", chipCount: 92, cardsRemaining: 0, presence: "Active" as const },
] as unknown as PlayerSeatView[];

describe("MichiganRecap", () => {
  it("shows the winner's total chips won and each loser's payment", () => {
    const summary: MichiganSummaryView = {
      winnerSeatIndex: 0,
      chipsWon: 19,
      payments: [
        { seatIndex: 1, chips: 5 },
        { seatIndex: 2, chips: 8 },
      ],
    };

    render(<MichiganRecap summary={summary} seats={seats} />);

    expect(screen.getByText("Alice")).toBeInTheDocument();
    expect(screen.getByText("+19")).toBeInTheDocument();
    expect(screen.getByText("-5")).toBeInTheDocument();
    expect(screen.getByText("-8")).toBeInTheDocument();
  });

  it("reports a stopped round with no winner as chips into the Kitty", () => {
    const summary: MichiganSummaryView = {
      winnerSeatIndex: null,
      chipsWon: 2,
      payments: [
        { seatIndex: 0, chips: 1 },
        { seatIndex: 1, chips: 1 },
      ],
    };

    render(<MichiganRecap summary={summary} seats={seats} />);

    expect(screen.getByText(/No winner/)).toBeInTheDocument();
    expect(screen.getByText(/2 to the Kitty/)).toBeInTheDocument();
    expect(screen.getAllByText("-1")).toHaveLength(2);
  });
});
