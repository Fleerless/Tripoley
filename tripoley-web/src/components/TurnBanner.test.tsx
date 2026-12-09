import { render, screen } from "@testing-library/react";
import { describe, expect, it } from "vitest";
import { TurnBanner } from "./TurnBanner";

describe("TurnBanner", () => {
  it("announces the turn when shown", () => {
    render(<TurnBanner show />);
    expect(screen.getByRole("status")).toHaveTextContent("Your turn");
  });

  it("renders nothing when it is not the player's turn", () => {
    const { container } = render(<TurnBanner show={false} />);
    expect(container).toBeEmptyDOMElement();
  });
});
