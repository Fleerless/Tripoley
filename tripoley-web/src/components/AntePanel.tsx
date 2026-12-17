import type { Game } from "../useGame";
import { useAnteGate } from "../useAnteGate";
import { AnteGate } from "./AnteGate";

export function AntePanel({ game }: { game: Game }) {
  const gs = game.gameState;
  const mySeatIndex = game.hand?.seatIndex ?? null;
  const { gate, iOwe, anted, secondsLeft, ante } = useAnteGate(gs ?? null, mySeatIndex, game.ante);

  if (!gs || !gate) return null;

  const handleLeave = () => {
    if (!window.confirm("Leave the game? You forfeit your chips to the pools.")) return;
    void game.leaveRoom();
  };

  return (
    <AnteGate
      gate={gate}
      tableSeats={gs.seats}
      mySeatIndex={mySeatIndex}
      iOwe={iOwe}
      anted={anted}
      secondsLeft={secondsLeft}
      onAnte={ante}
      onLeave={handleLeave}
    />
  );
}
