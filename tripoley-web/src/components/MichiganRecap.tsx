import { motion } from "motion/react";
import type { MichiganSummaryView, PlayerSeatView } from "../api/contracts";
import { seatName } from "../lib/seats";

interface MichiganRecapProps {
  summary: MichiganSummaryView;
  seats: PlayerSeatView[];
}

export function MichiganRecap({ summary, seats }: MichiganRecapProps) {
  const { winnerSeatIndex, chipsWon, payments } = summary;
  return (
    <motion.div
      className="poker-panel poker-showdown michigan-recap"
      initial={{ opacity: 0, scale: 0.9, x: "-50%", y: "-50%" }}
      animate={{ opacity: 1, scale: 1, x: "-50%", y: "-50%" }}
      exit={{ opacity: 0, scale: 0.9, x: "-50%", y: "-50%" }}
    >
      <div className="poker-title">Round Over</div>
      {winnerSeatIndex !== null ? (
        <div className="poker-showdown-row winner">
          <span className="poker-showdown-name">{seatName(seats, winnerSeatIndex)}</span>
          <span className="poker-badge">+{chipsWon}</span>
        </div>
      ) : (
        <div className="poker-carryover">No winner. {chipsWon} to the Kitty.</div>
      )}
      {payments.map((payment) => (
        <div key={payment.seatIndex} className="poker-showdown-row">
          <span className="poker-showdown-name">{seatName(seats, payment.seatIndex)}</span>
          <span className="poker-badge loss">-{payment.chips}</span>
        </div>
      ))}
    </motion.div>
  );
}
