import { useId } from "react";

export function StakeSlider({
  label,
  value,
  min,
  max,
  onChange,
  ariaLabel,
}: {
  label: string;
  value: number;
  min: number;
  max: number;
  onChange: (next: number) => void;
  ariaLabel: string;
}) {
  const inputId = useId();

  return (
    <div className="field stake-field">
      <label className="field-label" htmlFor={inputId}>
        {label}
      </label>
      <div className="slider-row">
        <input
          id={inputId}
          aria-label={ariaLabel}
          type="range"
          min={min}
          max={max}
          step={1}
          value={value}
          onChange={(e) => onChange(Number(e.target.value))}
        />
        <span className="slider-value">{value}</span>
      </div>
    </div>
  );
}
