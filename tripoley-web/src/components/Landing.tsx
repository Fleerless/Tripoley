import { useState } from "react";
import type { Identity } from "../api/session";
import type { Game } from "../useGame";
import { ConnectionStatus } from "./ConnectionStatus";

function clampInt(value: string, min: number, max: number): number {
  const n = Math.round(Number(value));
  if (!Number.isFinite(n)) return min;
  return Math.min(max, Math.max(min, n));
}

export function Landing({
  game,
  identity,
  onSignOut,
}: {
  game: Game;
  identity: Identity;
  onSignOut: () => void;
}) {
  const [code, setCode] = useState("");
  const [codeError, setCodeError] = useState(false);
  const [anteAmount, setAnteAmount] = useState(1);
  const [maxRaise, setMaxRaise] = useState(10);

  const name = identity.displayName;

  const createRoom = () => game.createRoom(anteAmount, maxRaise);

  const joinByCode = () => {
    if (code.trim().length === 0) {
      setCodeError(true);
      return;
    }
    setCodeError(false);
    game.joinRoom(code);
  };

  const joinListedRoom = (roomCode: string) => game.joinRoom(roomCode);

  return (
    <div className="screen">
      <ConnectionStatus connected={game.connected} error={game.error} />

      <div className="panel">
        <div className="whoami">
          <span className="field-label">
            playing as <strong>{name}</strong>
            {identity.isGuest && " (guest)"}
          </span>
          <button className="link-btn" onClick={onSignOut}>
            sign out
          </button>
        </div>

        <div className="create-room">
          <div className="stakes">
            <label className="field stake-field">
              <span className="field-label">ante (chips per pool)</span>
              <input
                aria-label="ante per pool"
                type="number"
                min={1}
                max={5}
                value={anteAmount}
                onChange={(e) => setAnteAmount(clampInt(e.target.value, 1, 5))}
              />
            </label>
            <label className="field stake-field">
              <span className="field-label">max poker raise</span>
              <input
                aria-label="max poker raise"
                type="number"
                min={1}
                max={25}
                value={maxRaise}
                onChange={(e) => setMaxRaise(clampInt(e.target.value, 1, 25))}
              />
            </label>
          </div>
          <button className="btn-primary" onClick={createRoom}>
            create room
          </button>
        </div>

        <div className="divider">or join by code</div>

        <div className="field">
          <div className="join-row">
            <input
              aria-label="room code"
              value={code}
              onChange={(e) => {
                setCode(e.target.value);
                if (codeError) setCodeError(false);
              }}
              style={codeError ? { outline: "2px solid crimson" } : undefined}
            />
            <button onClick={joinByCode}>join</button>
          </div>
          {codeError && <span className="field-error">enter a room code</span>}
        </div>
      </div>

      <div className="panel">
        <h3>open rooms</h3>
        {game.openRooms.length === 0 && <p className="muted">(no open rooms)</p>}
        <div className="room-list">
          {game.openRooms.map((room) => (
            <button key={room.code} className="room-button" onClick={() => joinListedRoom(room.code)}>
              <span className="room-code">{room.code}</span>
              <span className="room-stakes">
                ante {room.antePerDeal}/deal · max raise {room.maxRaise}
              </span>
              <span className="room-count">
                {room.playerCount}/{room.capacity}
              </span>
            </button>
          ))}
        </div>
      </div>
    </div>
  );
}
