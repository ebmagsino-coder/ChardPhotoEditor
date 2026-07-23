import { adjustmentRange, type AdjustmentType } from '../types/domain';

interface Props {
  adjustments: Record<AdjustmentType, number>;
  onAdjust: (type: AdjustmentType, value: number) => void;
  onReset: (type: AdjustmentType) => void;
  onResetAll: () => void;
}

// Lightroom-style grouping
const GROUPS: { title: string; types: AdjustmentType[] }[] = [
  { title: 'Light', types: ['Exposure', 'Contrast', 'Highlights', 'Shadows', 'Brightness'] },
  { title: 'Color', types: ['Temperature', 'Tint', 'Saturation'] },
  { title: 'Effects', types: ['Clarity', 'Texture', 'Dehaze', 'Vignette', 'FilmGrain', 'Sharpening'] },
  { title: 'AI', types: ['PortraitBlur'] },
];

const LABELS: Record<AdjustmentType, string> = {
  Exposure: 'Exposure', Contrast: 'Contrast', Saturation: 'Saturation',
  Brightness: 'Whites', Temperature: 'Temp', Tint: 'Tint',
  Highlights: 'Highlights', Shadows: 'Shadows', Sharpening: 'Sharpening',
  Vignette: 'Vignette', FilmGrain: 'Grain', Clarity: 'Clarity',
  Texture: 'Texture', Dehaze: 'Dehaze', PortraitBlur: 'Blur',
};

export function AdjustmentPanel({ adjustments, onAdjust, onReset, onResetAll }: Props) {
  return (
    <div className="lr-panel" data-testid="adjustment-panel">
      <div className="lr-panel-header">
        <button className="lr-reset-all" onClick={onResetAll} data-testid="reset-all-button">Reset</button>
      </div>
      {GROUPS.map(group => (
        <div key={group.title} className="lr-group">
          <div className="lr-group-title">{group.title}</div>
          {group.types.map(type => {
            const { min, max } = adjustmentRange(type);
            const value = adjustments[type];
            const pct = ((value - min) / (max - min)) * 100;
            const isNonZero = value !== 0;
            return (
              <div key={type} className="lr-slider" data-testid={`slider-${type}`}>
                <div className="lr-slider-header">
                  <span className="lr-label">{LABELS[type]}</span>
                  <span className={`lr-value ${isNonZero ? 'active' : ''}`}
                    onDoubleClick={() => onReset(type)} title="Double-click to reset"
                    data-testid={`reset-${type}`}>
                    {value > 0 ? `+${value}` : value}
                  </span>
                </div>
                <div className="lr-track">
                  {/* Center marker for bipolar sliders */}
                  {min < 0 && <div className="lr-center-mark" />}
                  {/* Fill bar */}
                  <div className="lr-fill" style={
                    min < 0
                      ? { left: `${Math.min(pct, 50)}%`, width: `${Math.abs(pct - 50)}%` }
                      : { left: '0%', width: `${pct}%` }
                  } />
                  <input
                    type="range" min={min} max={max} step={1} value={value}
                    onChange={e => onAdjust(type, Number(e.target.value))}
                    data-testid={`slider-input-${type}`}
                  />
                </div>
              </div>
            );
          })}
        </div>
      ))}
    </div>
  );
}
