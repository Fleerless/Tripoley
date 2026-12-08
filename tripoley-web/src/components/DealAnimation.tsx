import { motion } from "motion/react";
import type { CardDto, PlayerSeatView } from "../api/contracts";
import { orderFromSelf, seatPosition } from "../lib/seats";
import { Card } from "./Card";

const BACK: CardDto = { suit: "Spades", rank: "Two" };

interface DealAnimationProps {
  seats: PlayerSeatView[];
  mySeatIndex: number | null;
  variant: "mat" | "mobile";
}

export function DealAnimation({ seats, mySeatIndex, variant }: DealAnimationProps) {
  if (variant === "mobile") {
    return (
      <div className="deal-animation deal-animation-mobile">
        <div className="deal-animation-fan">
          {seats.map((seat, i) => (
            <motion.span
              key={seat.seatIndex}
              className="deal-card"
              initial={{ y: -18, opacity: 0 }}
              animate={{ y: 0, opacity: 1 }}
              transition={{ delay: i * 0.12 }}
            >
              <Card card={BACK} back />
            </motion.span>
          ))}
        </div>
        <div className="deal-animation-label">New deal</div>
      </div>
    );
  }

  const ordered = orderFromSelf(seats, mySeatIndex);
  return (
    <div className="deal-animation deal-animation-mat">
      {ordered.map((seat, i) => {
        const { left, top } = seatPosition(i, ordered.length);
        return (
          <motion.div
            key={seat.seatIndex}
            className="deal-card"
            initial={{ left: "50%", top: "50%", opacity: 0, scale: 0.6 }}
            animate={{ left, top, opacity: 1, scale: 1 }}
            transition={{ duration: 0.5, delay: i * 0.12 }}
          >
            <Card card={BACK} back />
          </motion.div>
        );
      })}
      <div className="deal-animation-label">New deal</div>
    </div>
  );
}
