import type { Game } from "../useGame";
import { seatName } from "../lib/seats";
import { usePokerShowdown } from "../usePokerShowdown";
import { PokerBetting } from "./PokerBetting";
import { PokerSelection } from "./PokerSelection";
import { PokerShowdown } from "./PokerShowdown";

interface PokerSelectionControls {
  pickedCount: number;
  onConfirm: () => void;
  onClear: () => void;
}

export function PokerPanel({
  game,
  onRefill,
  selection,
}: {
  game: Game;
  onRefill: () => void;
  selection: PokerSelectionControls;
}) {
  const gs = game.gameState;
  const { showdown, confirmed, confirm } = usePokerShowdown(gs ?? null, game.confirmPokerResult);

  if (!gs || gs.phase !== "PokerInProgress" || !gs.poker) return null;

  const poker = gs.poker;
  const mySeatIndex = game.hand?.seatIndex ?? null;

  if (poker.phase === "SelectingCards") {
    const waitingNames = poker.seats
      .filter((s) => !s.hasSelected)
      .map((s) => seatName(gs.seats, s.seatIndex));
    return (
      <PokerSelection
        pickedCount={selection.pickedCount}
        submitted={game.hand?.pokerSelection != null}
        waitingNames={waitingNames}
        onConfirm={selection.onConfirm}
        onClear={selection.onClear}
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
