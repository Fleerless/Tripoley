import { render, screen } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { describe, expect, it, vi } from "vitest";
import { PokerSelection } from "./PokerSelection";

describe("PokerSelection", () => {
  it("enables confirm only at exactly five cards", async () => {
    const onConfirm = vi.fn();
    const { rerender } = render(
      <PokerSelection pickedCount={4} submitted={false} waitingNames={[]} onConfirm={onConfirm} onClear={vi.fn()} />,
    );
    expect(screen.getByRole("button", { name: "Confirm" })).toBeDisabled();

    rerender(
      <PokerSelection pickedCount={5} submitted={false} waitingNames={[]} onConfirm={onConfirm} onClear={vi.fn()} />,
    );
    const confirm = screen.getByRole("button", { name: "Confirm" });
    expect(confirm).toBeEnabled();
    await userEvent.click(confirm);
    expect(onConfirm).toHaveBeenCalledOnce();
  });

  it("enables deselect all only once something is picked", async () => {
    const onClear = vi.fn();
    const { rerender } = render(
      <PokerSelection pickedCount={0} submitted={false} waitingNames={[]} onConfirm={vi.fn()} onClear={onClear} />,
    );
    expect(screen.getByRole("button", { name: "Deselect all" })).toBeDisabled();

    rerender(
      <PokerSelection pickedCount={2} submitted={false} waitingNames={[]} onConfirm={vi.fn()} onClear={onClear} />,
    );
    await userEvent.click(screen.getByRole("button", { name: "Deselect all" }));
    expect(onClear).toHaveBeenCalledOnce();
  });

  it("shows a waiting state naming who still has to choose", () => {
    render(
      <PokerSelection pickedCount={5} submitted waitingNames={["Bob"]} onConfirm={vi.fn()} onClear={vi.fn()} />,
    );
    expect(screen.getByText("Your five cards are set")).toBeInTheDocument();
    expect(screen.getByText(/Waiting for Bob/)).toBeInTheDocument();
  });
});
