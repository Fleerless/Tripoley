import type { PlayerSeatView, PokerShowdownView } from "../api/contracts";
import { Card, cardKey } from "./Card";
import { seatName } from "../lib/seats";

interface PokerShowdownProps {
  showdown: PokerShowdownView;
  tableSeats: PlayerSeatView[];
  confirmed: boolean;
  onContinue: () => void;
}

export function PokerShowdown({ showdown, tableSeats, confirmed, onContinue }: PokerShowdownProps) {
  return (
    <div className="poker-panel poker-showdown">
      <div className="poker-title">Showdown</div>
      {showdown.awards.map((award) => (
        <div
          key={award.seatIndex}
          className={["poker-showdown-row", award.chips > 0 ? "winner" : ""].filter(Boolean).join(" ")}
        >
          <span className="poker-showdown-name">{seatName(tableSeats, award.seatIndex)}</span>
          <span className="poker-card-row">
            {award.hand.map((card) => (
              <Card key={`${award.seatIndex}-${cardKey(card)}`} card={card} />
            ))}
          </span>
          {award.chips > 0 && <span className="poker-badge">+{award.chips}</span>}
        </div>
      ))}
      {showdown.carryover > 0 && (
        <div className="poker-carryover">Carried over: {showdown.carryover}</div>
      )}
      {confirmed ? (
        <div className="poker-wait">Waiting for others…</div>
      ) : (
        <button type="button" className="poker-btn" onClick={onContinue}>
          Continue
        </button>
      )}
    </div>
  );
}
