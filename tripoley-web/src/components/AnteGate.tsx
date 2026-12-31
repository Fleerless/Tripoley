import type { AnteGateView, PlayerSeatView } from "../api/contracts";
import { seatName } from "../lib/seats";
import { features } from "../native/features";

const COUNTDOWN_FROM = 10;

interface AnteGateProps {
  gate: AnteGateView;
  tableSeats: PlayerSeatView[];
  mySeatIndex: number | null;
  iOwe: boolean;
  anted: boolean;
  secondsLeft: number | null;
  myChips: number;
  onAnte: () => void;
  onLeave: () => void;
  onRefill: () => void;
}

export function AnteGate({
  gate,
  tableSeats,
  mySeatIndex,
  iOwe,
  anted,
  secondsLeft,
  myChips,
  onAnte,
  onLeave,
  onRefill,
}: AnteGateProps) {
  const waitingOn = gate.seatsOwing
    .filter((seat) => seat !== mySeatIndex)
    .map((seat) => seatName(tableSeats, seat));
  const showCountdown = secondsLeft !== null && secondsLeft <= COUNTDOWN_FROM;
  const shortBy = gate.cost - myChips;

  return (
    <div className="poker-panel ante-gate">
      <div className="poker-title">Ante up</div>
      <p className="ante-blurb">{gate.cost} chips to the pools for the next deal.</p>

      {iOwe && !anted ? (
        <>
          {showCountdown && (
            <div className="ante-countdown" role="timer">
              {secondsLeft}s to ante or you forfeit and leave
            </div>
          )}
          {shortBy > 0 && <p className="ante-blurb">You need {shortBy} more chips to ante.</p>}
          <div className="ante-actions">
            {shortBy > 0 ? (
              features().buyChips && (
                <button type="button" className="poker-btn" onClick={onRefill}>
                  Refill chips
                </button>
              )
            ) : (
              <button type="button" className="poker-btn" onClick={onAnte}>
                Ante {gate.cost}
              </button>
            )}
            <button type="button" className="poker-btn poker-fold" onClick={onLeave}>
              Leave game
            </button>
          </div>
        </>
      ) : (
        <div className="poker-wait">
          {waitingOn.length > 0 ? `Waiting for ${waitingOn.join(", ")}…` : "Dealing…"}
        </div>
      )}
    </div>
  );
}
