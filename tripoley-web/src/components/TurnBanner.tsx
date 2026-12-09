interface TurnBannerProps {
  show: boolean;
}

export function TurnBanner({ show }: TurnBannerProps) {
  if (!show) return null;
  return (
    <div className="turn-banner" role="status" aria-live="polite">
      Your turn
    </div>
  );
}
