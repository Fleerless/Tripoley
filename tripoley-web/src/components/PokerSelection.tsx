interface PokerSelectionProps {
  pickedCount: number;
  submitted: boolean;
  waitingNames: string[];
  onConfirm: () => void;
  onClear: () => void;
}

export function PokerSelection({ pickedCount, submitted, waitingNames, onConfirm, onClear }: PokerSelectionProps) {
  if (submitted) {
    return (
      <div className="poker-panel poker-selection">
        <div className="poker-title">Your five cards are set</div>
        <div className="poker-wait">
          {waitingNames.length > 0 ? `Waiting for ${waitingNames.join(", ")}` : "Starting betting…"}
        </div>
      </div>
    );
  }

  return (
    <div className="poker-panel poker-selection">
      <div className="poker-title">Pick five cards for poker ({pickedCount}/5)</div>
      <div className="poker-hint">Tap cards in your hand to choose them.</div>
      <div className="poker-actions">
        <button type="button" className="poker-btn" disabled={pickedCount === 0} onClick={onClear}>
          Deselect all
        </button>
        <button type="button" className="poker-btn" disabled={pickedCount !== 5} onClick={onConfirm}>
          Confirm
        </button>
      </div>
    </div>
  );
}
