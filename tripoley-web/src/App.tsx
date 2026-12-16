import type { Identity } from "./api/session";
import { useGame } from "./useGame";
import { useSession } from "./useSession";
import { Welcome } from "./components/Welcome";
import { Landing } from "./components/Landing";
import { Lobby } from "./components/Lobby";
import { Table } from "./components/Table";

export default function App() {
  const { identity, refresh, signOut } = useSession();

  if (!identity) {
    return (
      <div className="app">
        <div className="sign">Tripoley</div>
        <Welcome onSignedIn={refresh} />
      </div>
    );
  }

  return <GameShell identity={identity} onSignOut={signOut} />;
}

function GameShell({ identity, onSignOut }: { identity: Identity; onSignOut: () => void }) {
  const game = useGame();
  const next = game.gameState?.nextCard ?? null;

  const handleLeave = () => {
    if (!window.confirm("Leave the game?")) return;
    void game.leaveRoom();
  };

  if (game.room === null) {
    return (
      <div className="app">
        <div className="sign">Tripoley</div>
        <Landing game={game} identity={identity} onSignOut={onSignOut} />
      </div>
    );
  }

  if (game.room.state === "Lobby") {
    return (
      <div className="app">
        <div className="sign">Tripoley</div>
        <Lobby game={game} room={game.room} />
      </div>
    );
  }

  return (
    <div className="app">
      <div className="sign">Tripoley</div>
      <Table game={game} />
      <div className="statusbar">
        <button className="leave-btn" onClick={handleLeave}>
          Leave
        </button>
        <span>{game.connected ? "connected" : "connecting…"}</span>
        {game.gameState && (
          <span>
            {game.gameState.roundPhase ?? "—"}
            {game.gameState.roundPhase === "RunStopped" && " — run stopped; new suit"}
            {next && ` · next: ${next.rank} of ${next.suit}`}
          </span>
        )}
        {game.error && <span className="status-err">error: {game.error}</span>}
        <span className="status-version">
          v{(import.meta.env.VITE_APP_VERSION as string | undefined) ?? "dev"}
        </span>
      </div>
    </div>
  );
}
