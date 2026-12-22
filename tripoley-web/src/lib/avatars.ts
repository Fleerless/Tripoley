export interface AvatarStyle {
  label: string;
  glyph: string;
  from: string;
  to: string;
}

const AVATARS: Record<string, AvatarStyle> = {
  "neon-cat": { label: "Neon Cat", glyph: "✦", from: "#ff5d8f", to: "#7a1d54" },
  "synth-wave": { label: "Synth Wave", glyph: "♪", from: "#7b5cff", to: "#2a1b6e" },
  "vhs-tape": { label: "VHS Tape", glyph: "▭", from: "#4a5568", to: "#1a202c" },
  boombox: { label: "Boombox", glyph: "◉", from: "#ffb15c", to: "#a1531a" },
  "arcade-ghost": { label: "Arcade Ghost", glyph: "☺", from: "#3ad6ff", to: "#0d5a78" },
  "rubik-cube": { label: "Rubik Cube", glyph: "▣", from: "#4ade80", to: "#14532d" },
  "pixel-heart": { label: "Pixel Heart", glyph: "♥", from: "#ff4d6d", to: "#7f1d1d" },
  "chrome-skull": { label: "Chrome Skull", glyph: "☠", from: "#cbd5e1", to: "#475569" },
  "laser-grid": { label: "Laser Grid", glyph: "▦", from: "#f472b6", to: "#312e81" },
  "sunset-palm": { label: "Sunset Palm", glyph: "☀", from: "#fbbf24", to: "#be123c" },
  cassette: { label: "Cassette", glyph: "▤", from: "#d9b36b", to: "#5c4318" },
  "retro-robot": { label: "Retro Robot", glyph: "⚙", from: "#60a5fa", to: "#1e3a8a" },
};

const FALLBACK: AvatarStyle = { label: "Player", glyph: "?", from: "#1b3147", to: "#0d2032" };

export function avatarStyle(key: string | null): AvatarStyle {
  return (key && AVATARS[key]) || FALLBACK;
}
