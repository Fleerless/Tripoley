import { useSyncExternalStore } from "react";

const STACKED_QUERY = "(orientation: portrait), (orientation: landscape) and (max-height: 600px)";

function subscribe(onChange: () => void): () => void {
  const mediaQuery = window.matchMedia(STACKED_QUERY);
  mediaQuery.addEventListener("change", onChange);
  return () => mediaQuery.removeEventListener("change", onChange);
}

function getSnapshot(): boolean {
  return window.matchMedia(STACKED_QUERY).matches;
}

function getServerSnapshot(): boolean {
  return false;
}

export function useStackedTable(): boolean {
  return useSyncExternalStore(subscribe, getSnapshot, getServerSnapshot);
}
