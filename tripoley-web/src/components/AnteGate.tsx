import type { AnteGateView, PlayerSeatView } from "../api/contracts";
import { seatName } from "../lib/seats";

const COUNTDOWN_FROM = 10;

interface AnteGateProps {
  gate: AnteGateView;
  tableSeats: PlayerSeatView[];
  mySeatIndex: number | null;
  iOwe: boolean;
  anted: boolean;
  secondsLeft: number | null;
  onAnte: () => void;
  onLeave: () => void;
}

export function AnteGate({ gate, tableSeats, mySeatIndex, iOwe, anted, secondsLeft, onAnte, onLeave }: AnteGateProps) {
  const waitingOn = gate.seatsOwing
    .filter((seat) => seat !== mySeatIndex)
    .map((seat) => seatName(tableSeats, seat));
  const showCountdown = secondsLeft !== null && secondsLeft <= COUNTDOWN_FROM;

  return (
    <div className="poker-panel ante-gate">
      <div className="poker-title">Ante up</div>
      <p className="ante-blurb">
        {gate.cost} chips to the pools for the next deal. These are real chips from your bank, and
        you keep them in play only if you ante.
      </p>

      {iOwe && !anted ? (
        <>
          {showCountdown && (
            <div className="ante-countdown" role="timer">
              {secondsLeft}s to ante or you forfeit and leave
            </div>
          )}
          <div className="ante-actions">
            <button type="button" className="poker-btn" onClick={onAnte}>
              Ante {gate.cost}
            </button>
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
