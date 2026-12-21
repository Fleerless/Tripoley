import type { Game } from "../useGame";
import { usePokerShowdown } from "../usePokerShowdown";
import { PokerBetting } from "./PokerBetting";
import { PokerSelection } from "./PokerSelection";
import { PokerShowdown } from "./PokerShowdown";

export function PokerPanel({ game, onRefill }: { game: Game; onRefill: () => void }) {
  const gs = game.gameState;
  const { showdown, confirmed, confirm } = usePokerShowdown(gs ?? null, game.confirmPokerResult);

  if (!gs || gs.phase !== "PokerInProgress" || !gs.poker) return null;

  const poker = gs.poker;
  const mySeatIndex = game.hand?.seatIndex ?? null;

  if (poker.phase === "SelectingCards") {
    return (
      <PokerSelection
        hand={game.hand?.hand ?? []}
        selection={game.hand?.pokerSelection ?? null}
        seats={poker.seats}
        tableSeats={gs.seats}
        onConfirm={game.selectPokerCards}
      />
    );
  }

  if (poker.phase === "Betting") {
    const myChips = gs.seats.find((s) => s.seatIndex === mySeatIndex)?.chipCount ?? 0;
    return (
      <PokerBetting
        poker={poker}
        tableSeats={gs.seats}
        mySeatIndex={mySeatIndex}
        myChips={myChips}
        legalActions={game.hand?.legalPokerActions ?? []}
        onAction={game.pokerAction}
        onRefill={onRefill}
      />
    );
  }

  if (poker.phase === "AwaitingConfirmation" && showdown) {
    return (
      <PokerShowdown
        showdown={showdown}
        tableSeats={gs.seats}
        confirmed={confirmed}
        onContinue={confirm}
      />
    );
  }

  return null;
}
