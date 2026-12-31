import { useState } from "react";
import type { PassivePlacement } from "./types";

function LobbyHouseAd({ roomCode }: { roomCode: string | undefined }) {
  const [copied, setCopied] = useState(false);

  const copyCode = async () => {
    if (roomCode === undefined) return;
    try {
      await navigator.clipboard.writeText(roomCode);
      setCopied(true);
    } catch {
      setCopied(false);
    }
  };

  return (
    <>
      <span className="house-ad-title">invite a friend</span>
      <span className="house-ad-copy">share the room code and fill the table</span>
      {roomCode !== undefined && (
        <button onClick={() => void copyCode()}>{copied ? "copied" : `copy code ${roomCode}`}</button>
      )}
    </>
  );
}

function LandingHouseAd() {
  return (
    <>
      <span className="house-ad-title">tripoley</span>
      <span className="house-ad-copy">michigan rummy, hearts and poker in one neon night</span>
    </>
  );
}

export function HouseAd({ placement, roomCode }: { placement: PassivePlacement; roomCode?: string }) {
  return (
    <div className="house-ad">
      {placement === "lobby" ? <LobbyHouseAd roomCode={roomCode} /> : <LandingHouseAd />}
    </div>
  );
}
