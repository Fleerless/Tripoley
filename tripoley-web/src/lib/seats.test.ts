import { describe, expect, it } from "vitest";
import type { PlayerSeatView } from "../api/contracts";
import { orderFromSelf, partitionSeats, seatPosition } from "./seats";

function seat(seatIndex: number): PlayerSeatView {
  return { seatIndex, name: `P${seatIndex}`, chipCount: 9, cardsRemaining: 13, presence: "Active" };
}

describe("partitionSeats", () => {
  it("excludes self and sorts opponents by seat index", () => {
    const { opponents, self } = partitionSeats([seat(2), seat(0), seat(3), seat(1)], 1);
    expect(opponents.map((s) => s.seatIndex)).toEqual([0, 2, 3]);
    expect(self?.seatIndex).toBe(1);
  });

  it("returns null self and all seats as opponents when mySeatIndex is null", () => {
    const { opponents, self } = partitionSeats([seat(0), seat(1)], null);
    expect(self).toBeNull();
    expect(opponents.map((s) => s.seatIndex)).toEqual([0, 1]);
  });

  it("returns null self when the seat index is not present", () => {
    expect(partitionSeats([seat(0), seat(1)], 5).self).toBeNull();
  });

  it("does not mutate the input array", () => {
    const seats = [seat(2), seat(0), seat(1)];
    partitionSeats(seats, 0);
    expect(seats.map((s) => s.seatIndex)).toEqual([2, 0, 1]);
  });
});

describe("orderFromSelf", () => {
  it("rotates the seats so self comes first", () => {
    const ordered = orderFromSelf([seat(0), seat(1), seat(2), seat(3)], 2);
    expect(ordered.map((s) => s.seatIndex)).toEqual([2, 3, 0, 1]);
  });

  it("returns the seats unchanged when mySeatIndex is null or absent", () => {
    const seats = [seat(0), seat(1)];
    expect(orderFromSelf(seats, null)).toBe(seats);
    expect(orderFromSelf(seats, 9)).toBe(seats);
  });
});

describe("seatPosition", () => {
  it("places the self seat at bottom-center", () => {
    const pos = seatPosition(0);
    expect(pos.left).toBe("50%");
    expect(pos.top).toBe("90%");
  });

  it("never places an opponent at top-center under the logo", () => {
    const opponents = [1, 2, 3, 4, 5, 6, 7, 8].map((i) => seatPosition(i));
    const atTopCenter = opponents.some(
      (p) => p.left === "50%" && Number.parseFloat(p.top) < 20,
    );
    expect(atTopCenter).toBe(false);
  });

  it("fills left then right in pairs that mirror each other", () => {
    for (let pair = 0; pair < 4; pair++) {
      const left = seatPosition(1 + pair * 2);
      const right = seatPosition(2 + pair * 2);
      expect(Number.parseFloat(left.left)).toBeLessThan(50);
      expect(Number.parseFloat(right.left)).toBeGreaterThan(50);
      expect(Number.parseFloat(right.top)).toBeCloseTo(Number.parseFloat(left.top));
      expect(Number.parseFloat(right.left)).toBeCloseTo(100 - Number.parseFloat(left.left));
    }
  });
});
