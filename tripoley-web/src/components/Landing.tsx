import { useState } from "react";
import type { Identity } from "../api/session";
import type { Game } from "../useGame";
import { AdSlot } from "../ads/AdSlot";
import { ConnectionStatus } from "./ConnectionStatus";
import { StakeSlider } from "./StakeSlider";

export function Landing({
  game,
  identity,
  onSignOut,
  onOpenProfile,
}: {
  game: Game;
  identity: Identity;
  onSignOut: () => void;
  onOpenProfile: () => void;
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
      <div className="landing-header">
        <ConnectionStatus connected={game.connected} error={game.error} />
        <a className="link-btn" href="/how-to-play.html">
          how to play
        </a>
        <a className="link-btn" href="/privacy-policy.html">
          privacy
        </a>
      </div>

      <div className="panel">
        <div className="whoami">
          <span className="field-label">
            <strong>{name}</strong>
            {identity.isGuest && " (guest)"}
          </span>
          <span>
            {!identity.isGuest && (
              <button className="link-btn" onClick={onOpenProfile}>
                profile
              </button>
            )}
            <button className="link-btn" onClick={onSignOut}>
              sign out
            </button>
          </span>
        </div>
        {identity.isGuest && (
          <p className="muted">Sign in with Google to keep your stats, achievements and profile.</p>
        )}

        <div className="create-room">
          <div className="stakes">
            <StakeSlider
              label="ante (per pool)"
              ariaLabel="ante per pool"
              min={1}
              max={5}
              value={anteAmount}
              onChange={setAnteAmount}
            />
            <StakeSlider
              label="max poker raise"
              ariaLabel="max poker raise"
              min={1}
              max={25}
              value={maxRaise}
              onChange={setMaxRaise}
            />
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

      <AdSlot placement="landing" />
    </div>
  );
}
