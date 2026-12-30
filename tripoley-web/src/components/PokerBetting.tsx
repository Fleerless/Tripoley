import { useState } from "react";
import type { PlayerSeatView, PokerActionType, PokerStateView } from "../api/contracts";
import { seatName } from "../lib/seats";
import { features } from "../native/features";

interface PokerBettingProps {
  poker: PokerStateView;
  tableSeats: PlayerSeatView[];
  mySeatIndex: number | null;
  myChips: number;
  legalActions: PokerActionType[];
  onAction: (type: PokerActionType, amount: number) => void;
  onRefill: () => void;
}

export function PokerBetting({
  poker,
  tableSeats,
  mySeatIndex,
  myChips,
  legalActions,
  onAction,
  onRefill,
}: PokerBettingProps) {
  const myCommitted = poker.seats.find((s) => s.seatIndex === mySeatIndex)?.committed ?? 0;
  const toCall = poker.currentBet - myCommitted;
  const can = (action: PokerActionType) => legalActions.includes(action);
  const canBet = can("Bet");
  const canRaise = can("Raise");
  const amountMax = canBet
    ? Math.min(poker.betLimit, myChips)
    : canRaise
      ? Math.min(poker.betLimit, myChips - toCall)
      : 0;

  const [amount, setAmount] = useState(1);
  const clamped = Math.max(1, Math.min(amount, amountMax || 1));

  return (
    <div className="poker-panel poker-betting">
      <div className="poker-title">Poker betting</div>
      <div className="poker-meta">
        <span>Pot {poker.pot}</span>
        <span>To match {poker.currentBet}</span>
        <span>Limit {poker.betLimit}</span>
      </div>
      <ul className="poker-seats">
        {poker.seats.map((seat) => (
          <li
            key={seat.seatIndex}
            className={[
              seat.folded ? "folded" : "",
              seat.seatIndex === poker.currentActorSeatIndex ? "turn" : "",
            ]
              .filter(Boolean)
              .join(" ")}
          >
            <span>{seatName(tableSeats, seat.seatIndex)}</span>
            <span>{seat.folded ? "folded" : `in ${seat.committed}`}</span>
          </li>
        ))}
      </ul>
      {legalActions.length > 0 ? (
        <div className="poker-actions">
          {can("Check") && (
            <button type="button" className="poker-btn" onClick={() => onAction("Check", 0)}>
              Check
            </button>
          )}
          {can("Call") && (
            <button type="button" className="poker-btn" onClick={() => onAction("Call", 0)}>
              Call {toCall}
            </button>
          )}
          {(canBet || canRaise) && amountMax >= 1 && (
            <span className="poker-raise">
              <input
                type="number"
                min={1}
                max={amountMax}
                value={clamped}
                aria-label="amount"
                onChange={(e) => setAmount(Number(e.target.value))}
              />
              <button
                type="button"
                className="poker-btn"
                onClick={() => onAction(canBet ? "Bet" : "Raise", clamped)}
              >
                {canBet ? "Bet" : "Raise"} {clamped}
              </button>
            </span>
          )}
          {toCall > 0 && !can("Call") && features().buyChips && (
            <button type="button" className="poker-btn" onClick={onRefill}>
              Refill
            </button>
          )}
          {can("Fold") && (
            <button type="button" className="poker-btn poker-fold" onClick={() => onAction("Fold", 0)}>
              Fold
            </button>
          )}
        </div>
      ) : (
        <div className="poker-wait">
          {poker.currentActorSeatIndex != null
            ? `Waiting for ${seatName(tableSeats, poker.currentActorSeatIndex)}`
            : "Settling…"}
        </div>
      )}
    </div>
  );
}
