import { AnimatePresence, LayoutGroup } from "motion/react";
import type { Game } from "../useGame";
import { OPPONENT_SEATS, orderFromSelf, partitionSeats, seatPosition } from "../lib/seats";
import { useStackedTable } from "../useStackedTable";
import { usePokerSelection } from "../usePokerSelection";
import { refillReason, useRefillPrompt } from "../useRefillPrompt";
import { useMuted, useShuffleSound, useTurnSound } from "../sound";
import { features } from "../native/features";
import { useTurnNative } from "../native/turnAlert";
import { AntePanel } from "./AntePanel";
import { CenterPile } from "./CenterPile";
import { DealAnimation } from "./DealAnimation";
import { HandDock } from "./HandDock";
import { HeartsReveal } from "./HeartsReveal";
import { MichiganRecap } from "./MichiganRecap";
import { PokerPanel } from "./PokerPanel";
import { Pools } from "./Pools";
import { RefillDialog } from "./RefillDialog";
import { Seat } from "./Seat";
import { SeatChip } from "./SeatChip";
import { TurnBanner } from "./TurnBanner";

export function Table({ game }: { game: Game }) {
  const gs = game.gameState;
  const mySeatIndex = game.hand?.seatIndex ?? null;
  const stacked = useStackedTable();
  const { muted, toggleMuted } = useMuted();
  useShuffleSound(gs?.phase, muted);

  const isMichiganTurn =
    mySeatIndex !== null &&
    gs?.phase === "MichiganRummyInProgress" &&
    gs.currentTurnSeatIndex === mySeatIndex;
  const isMyTurn =
    isMichiganTurn ||
    (mySeatIndex !== null &&
      gs?.poker?.phase === "Betting" &&
      gs.poker.currentActorSeatIndex === mySeatIndex);
  useTurnSound(isMyTurn, muted);
  useTurnNative(isMyTurn);

  const refill = useRefillPrompt(refillReason(gs ?? null, mySeatIndex, game.hand?.legalPokerActions ?? []));
  const refillDialog = refill.open && features().buyChips ? <RefillDialog onClose={refill.close} /> : null;

  const inPokerSelection =
    gs?.phase === "PokerInProgress" && gs.poker?.phase === "SelectingCards" && game.hand != null;
  const submittedSelection = game.hand?.pokerSelection ?? null;
  const picking = !!inPokerSelection && submittedSelection == null;
  const { picked, toggle, clear } = usePokerSelection(picking);

  const selfSelected = picking ? picked : (submittedSelection ?? undefined);
  const selfLegalPlays = inPokerSelection ? [] : (game.hand?.legalPlays ?? []);
  const selfOnCardClick = picking ? toggle : game.playCard;
  const pokerSelectionControls = {
    pickedCount: picked.length,
    onConfirm: () => game.selectPokerCards(picked),
    onClear: clear,
  };

  const muteButton = (
    <button
      type="button"
      className="mute-toggle"
      onClick={toggleMuted}
      aria-label={muted ? "Unmute" : "Mute"}
    >
      {muted ? "🔇" : "🔊"}
    </button>
  );

  if (stacked) {
    const { opponents, self } = partitionSeats(gs?.seats ?? [], mySeatIndex);
    return (
      <LayoutGroup>
        <div className="table-mobile">
          {muteButton}
          <div className="opp-strip">
            {opponents.map((seat) => (
              <SeatChip
                key={seat.seatIndex}
                seat={seat}
                isTurn={seat.seatIndex === gs?.currentTurnSeatIndex}
              />
            ))}
          </div>

          <div className="mobile-center">
            <Pools pools={gs?.pools ?? []} className="board-mobile" />
            <CenterPile card={gs?.lastPlayedCard ?? null} />
            <PokerPanel game={game} onRefill={refill.show} selection={pokerSelectionControls} />
            <AntePanel game={game} onRefill={refill.show} />
            <AnimatePresence>
              {gs?.phase === "DealComplete" && (
                <DealAnimation seats={gs.seats} mySeatIndex={mySeatIndex} variant="mobile" />
              )}
              {gs?.phase === "HeartsInProgress" && gs.heartsAwards && (
                <HeartsReveal
                  awards={gs.heartsAwards}
                  seats={gs.seats}
                  mySeatIndex={mySeatIndex}
                  variant="mobile"
                />
              )}
              {gs?.phase === "MichiganComplete" && gs.michiganSummary && (
                <MichiganRecap key="michigan-recap" summary={gs.michiganSummary} seats={gs.seats} />
              )}
            </AnimatePresence>
          </div>

          <TurnBanner show={isMichiganTurn} />
          {self && (
            <div className="self-row">
              <SeatChip seat={self} isTurn={self.seatIndex === gs?.currentTurnSeatIndex} isSelf />
            </div>
          )}

          <HandDock
            hand={game.hand?.hand ?? []}
            legalPlays={selfLegalPlays}
            selectedCards={selfSelected}
            selecting={picking}
            onCardClick={selfOnCardClick}
          />
          {refillDialog}
        </div>
      </LayoutGroup>
    );
  }

  const ordered = orderFromSelf(gs?.seats ?? [], mySeatIndex);

  return (
    <LayoutGroup>
      <div className="mat">
        {muteButton}
        <Pools pools={gs?.pools ?? []} />
        <CenterPile card={gs?.lastPlayedCard ?? null} />
        <PokerPanel game={game} onRefill={refill.show} selection={pokerSelectionControls} />
        <AntePanel game={game} onRefill={refill.show} />
        <TurnBanner show={isMichiganTurn} />

        {ordered.map((seat, i) => {
          const isSelf = seat.seatIndex === mySeatIndex;
          return (
            <Seat
              key={seat.seatIndex}
              seat={seat}
              isSelf={isSelf}
              isTurn={seat.seatIndex === gs?.currentTurnSeatIndex}
              position={seatPosition(i)}
              hand={isSelf ? game.hand?.hand : undefined}
              legalPlays={isSelf ? selfLegalPlays : undefined}
              selectedCards={isSelf ? selfSelected : undefined}
              selecting={isSelf ? picking : undefined}
              onCardClick={isSelf ? selfOnCardClick : undefined}
            />
          );
        })}

        {Array.from({ length: OPPONENT_SEATS + 1 - ordered.length }).map((_, k) => {
          const { left, top } = seatPosition(ordered.length + k);
          return (
            <div key={`open-${k}`} className="seat seat-open" style={{ left, top }}>
              <span className="seat-open-plate">Open</span>
            </div>
          );
        })}

        <AnimatePresence>
          {gs?.phase === "DealComplete" && (
            <DealAnimation seats={gs.seats} mySeatIndex={mySeatIndex} variant="mat" />
          )}
          {gs?.phase === "HeartsInProgress" && gs.heartsAwards && (
            <HeartsReveal
              awards={gs.heartsAwards}
              seats={gs.seats}
              mySeatIndex={mySeatIndex}
              variant="mat"
            />
          )}
          {gs?.phase === "MichiganComplete" && gs.michiganSummary && (
            <MichiganRecap key="michigan-recap" summary={gs.michiganSummary} seats={gs.seats} />
          )}
        </AnimatePresence>
        {refillDialog}
      </div>
    </LayoutGroup>
  );
}
