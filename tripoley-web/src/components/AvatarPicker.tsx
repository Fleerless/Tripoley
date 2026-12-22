import { useEffect } from "react";
import { avatarStyle } from "../lib/avatars";

export function Avatar({ avatarKey, size = 48 }: { avatarKey: string | null; size?: number }) {
  const style = avatarStyle(avatarKey);
  return (
    <span
      className="avatar"
      aria-hidden="true"
      style={{
        width: size,
        height: size,
        fontSize: size * 0.5,
        background: `linear-gradient(160deg, ${style.from}, ${style.to})`,
      }}
    >
      {style.glyph}
    </span>
  );
}

export function AvatarPicker({
  options,
  value,
  onChange,
}: {
  options: string[];
  value: string | null;
  onChange: (key: string) => void;
}) {
  return (
    <div className="avatar-grid" role="radiogroup" aria-label="avatar">
      {options.map((key) => (
        <button
          key={key}
          type="button"
          role="radio"
          aria-checked={key === value}
          aria-label={avatarStyle(key).label}
          className={key === value ? "avatar-option selected" : "avatar-option"}
          onClick={() => onChange(key)}
        >
          <Avatar avatarKey={key} />
        </button>
      ))}
    </div>
  );
}

export function AvatarDialog({
  options,
  value,
  onSelect,
  onClose,
}: {
  options: string[];
  value: string | null;
  onSelect: (key: string) => void;
  onClose: () => void;
}) {
  useEffect(() => {
    const onKeyDown = (e: KeyboardEvent) => {
      if (e.key === "Escape") onClose();
    };
    document.addEventListener("keydown", onKeyDown);
    return () => document.removeEventListener("keydown", onKeyDown);
  }, [onClose]);

  return (
    <div className="modal-backdrop" onClick={onClose}>
      <div
        className="modal panel"
        role="dialog"
        aria-modal="true"
        aria-label="choose an avatar"
        onClick={(e) => e.stopPropagation()}
      >
        <div className="whoami">
          <h3>choose an avatar</h3>
          <button className="link-btn" onClick={onClose}>
            close
          </button>
        </div>
        <AvatarPicker options={options} value={value} onChange={onSelect} />
      </div>
    </div>
  );
}
