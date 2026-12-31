import { describe, expect, it } from "vitest";
import { roseToMyTurn } from "./turnAlert";

describe("roseToMyTurn", () => {
  it("fires only on the rising edge into the player's turn", () => {
    expect(roseToMyTurn(false, true)).toBe(true);
    expect(roseToMyTurn(true, true)).toBe(false);
    expect(roseToMyTurn(true, false)).toBe(false);
    expect(roseToMyTurn(false, false)).toBe(false);
  });
});
