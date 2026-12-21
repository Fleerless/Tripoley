import { AnimatePresence, LayoutGroup } from "motion/react";
import type { Game } from "../useGame";
import { orderFromSelf, partitionSeats, seatPosition } from "../lib/seats";
import { useIsMobile } from "../useIsMobile";
import { refillReason, useRefillPrompt } from "../useRefillPrompt";
import { useMuted, useShuffleSound, useTurnSound } from "../sound";
import { AntePanel } from "./AntePanel";
import { CenterPile } from "./CenterPile";
import { DealAnimation } from "./DealAnimation";
import { HandDock } from "./HandDock";
import { HeartsReveal } from "./HeartsReveal";
import { PokerPanel } from "./PokerPanel";
import { Pools } from "./Pools";
import { RefillDialog } from "./RefillDialog";
import { Seat } from "./Seat";
import { SeatChip } from "./SeatChip";
import { TurnBanner } from "./TurnBanner";

export function Table({ game }: { game: Game }) {
  const gs = game.gameState;
  const mySeatIndex = game.hand?.seatIndex ?? null;
  const isMobile = useIsMobile();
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

  const refill = useRefillPrompt(refillReason(gs ?? null, mySeatIndex, game.hand?.legalPokerActions ?? []));
  const refillDialog = refill.open ? <RefillDialog onClose={refill.close} /> : null;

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

  if (isMobile) {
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
            <PokerPanel game={game} onRefill={refill.show} />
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
            legalPlays={game.hand?.legalPlays ?? []}
            onPlay={game.playCard}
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
        <PokerPanel game={game} onRefill={refill.show} />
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
              position={seatPosition(i, ordered.length)}
              hand={isSelf ? game.hand?.hand : undefined}
              legalPlays={isSelf ? game.hand?.legalPlays : undefined}
              onPlay={isSelf ? game.playCard : undefined}
            />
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
        </AnimatePresence>
        {refillDialog}
      </div>
    </LayoutGroup>
  );
}
