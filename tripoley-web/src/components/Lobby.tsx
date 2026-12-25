import { useEffect, useRef, useState } from "react";
import type { Game } from "../useGame";
import type { RoomView } from "../api/contracts";
import { AdSlot } from "../ads/AdSlot";
import { ConnectionStatus } from "./ConnectionStatus";

export function Lobby({ game, room }: { game: Game; room: RoomView }) {
  const everyoneReadyAndPresent =
    room.members.length > 0 && room.members.every((member) => member.isReady && member.isConnected);
  const canStart = room.members.length >= 2 && everyoneReadyAndPresent;
  const hasBots = room.members.some((member) => member.isBot);

  const serverStrength = Number.isFinite(room.botAggression) ? room.botAggression : 0.5;
  const [strength, setStrength] = useState(serverStrength);
  const lastSent = useRef(serverStrength);

  useEffect(() => {
    if (serverStrength !== lastSent.current) setStrength(serverStrength);
  }, [serverStrength]);

  return (
    <div className="screen">
      <ConnectionStatus connected={game.connected} error={game.error} />

      <div className="panel">
        <h3>
          lobby · <span className="room-code">{room.code}</span>
        </h3>

        <ul className="member-list">
          {room.members.map((member) => (
            <li
              key={member.playerId}
              className={`member${member.isReady ? " ready" : ""}${!member.isBot && !member.isConnected ? " away" : ""}`}
            >
              <span className="member-name">
                {member.isBot ? (
                  <span className="bot-tag" aria-hidden="true">🤖</span>
                ) : (
                  <span className={`conn-dot${member.isConnected ? " online" : ""}`} />
                )}
                {member.name}
              </span>
              {member.isBot ? (
                <button
                  className="dismiss-bot"
                  aria-label={`dismiss ${member.name}`}
                  onClick={() => game.removeBot(member.playerId)}
                >
                  ×
                </button>
              ) : (
                <span className="member-status">
                  {!member.isConnected ? "away" : member.isReady ? "✓ ready" : "waiting…"}
                </span>
              )}
            </li>
          ))}
        </ul>

        <div className="lobby-actions">
          <button className="btn-primary" onClick={() => game.setReady(true)}>
            ready
          </button>
          <button onClick={() => game.setReady(false)}>unready</button>
        </div>

        <button
          className="btn-add-bot"
          onClick={() => game.addBot()}
          disabled={room.members.length >= room.maxPlayers}
        >
          add bot
        </button>

        {hasBots && (
          <div className="bot-strength">
            <label htmlFor="bot-strength">bot strength</label>
            <input
              id="bot-strength"
              type="range"
              min={0}
              max={1}
              step={0.1}
              value={strength}
              onChange={(e) => {
                const value = Number(e.target.value);
                setStrength(value);
                lastSent.current = value;
                void game.setBotStrength(value);
              }}
            />
            <span className="bot-strength-value">{Math.round(strength * 100)}%</span>
          </div>
        )}

        <button className="btn-start" onClick={() => game.startGame()} disabled={!canStart}>
          start game
        </button>
        {!canStart && (
          <p className="muted">need at least two players, all marked ready</p>
        )}

        <button className="leave-btn lobby-leave" onClick={() => game.leaveRoom()}>
          leave room
        </button>
      </div>

      <AdSlot placement="lobby" roomCode={room.code} />
    </div>
  );
}
