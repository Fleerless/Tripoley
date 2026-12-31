import type { PlayerSeatView } from "../api/contracts";

export function seatName(seats: PlayerSeatView[], seatIndex: number): string {
  return seats.find((s) => s.seatIndex === seatIndex)?.name ?? `Seat ${seatIndex + 1}`;
}

export function partitionSeats(
  seats: PlayerSeatView[],
  mySeatIndex: number | null,
): { opponents: PlayerSeatView[]; self: PlayerSeatView | null } {
  const opponents = seats
    .filter((s) => s.seatIndex !== mySeatIndex)
    .sort((a, b) => a.seatIndex - b.seatIndex);
  const self =
    mySeatIndex === null ? null : (seats.find((s) => s.seatIndex === mySeatIndex) ?? null);
  return { opponents, self };
}

export function orderFromSelf(
  seats: PlayerSeatView[],
  mySeatIndex: number | null,
): PlayerSeatView[] {
  if (mySeatIndex === null) return seats;
  const start = seats.findIndex((s) => s.seatIndex === mySeatIndex);
  if (start < 0) return seats;
  return [...seats.slice(start), ...seats.slice(0, start)];
}

export const OPPONENT_SEATS = 8;
const SEATS_PER_SIDE = OPPONENT_SEATS / 2;

export function seatPosition(displayIndex: number): { left: string; top: string } {
  if (displayIndex <= 0) return { left: "50%", top: "90%" };

  const order = (displayIndex - 1) % OPPONENT_SEATS;
  const onLeft = order % 2 === 0;
  const rowFromTop = Math.floor(order / 2);
  const rowFromBottom = SEATS_PER_SIDE - 1 - rowFromTop;
  const fraction = (rowFromBottom + 1) / (SEATS_PER_SIDE + 1);
  const angle = Math.PI / 2 + (onLeft ? 1 : -1) * fraction * Math.PI;

  return {
    left: `${50 + 42 * Math.cos(angle)}%`,
    top: `${50 + 40 * Math.sin(angle)}%`,
  };
}
