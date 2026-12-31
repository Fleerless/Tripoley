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

  const [draft, setDraft] = useState("1");
  const parsed = Number.parseInt(draft, 10);
  const amount = Math.max(1, Math.min(Number.isNaN(parsed) ? 1 : parsed, amountMax || 1));
  const setAmount = (next: number) => setDraft(String(Math.max(1, Math.min(next, amountMax || 1))));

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
              <button
                type="button"
                className="poker-step"
                onClick={() => setAmount(amount - 1)}
                disabled={amount <= 1}
                aria-label="decrease amount"
              >
                −
              </button>
              <input
                type="number"
                inputMode="numeric"
                min={1}
                max={amountMax}
                value={draft}
                aria-label="amount"
                onChange={(e) => setDraft(e.target.value)}
                onBlur={() => setDraft(String(amount))}
              />
              <button
                type="button"
                className="poker-step"
                onClick={() => setAmount(amount + 1)}
                disabled={amount >= amountMax}
                aria-label="increase amount"
              >
                +
              </button>
              <button
                type="button"
                className="poker-btn"
                onClick={() => onAction(canBet ? "Bet" : "Raise", amount)}
              >
                {canBet ? "Bet" : "Raise"} {amount}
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
