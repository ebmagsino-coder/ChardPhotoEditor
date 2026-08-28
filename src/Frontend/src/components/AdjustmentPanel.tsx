import { adjustmentRange, type AdjustmentType } from '../types/domain';

interface Props {
  adjustments: Record<AdjustmentType, number>;
  onAdjust: (type: AdjustmentType, value: number) => void;
  onReset: (type: AdjustmentType) => void;
  onResetAll: () => void;
}

// iPhone 15 Pro Max-style grouping
const GROUPS: { title: string; types: AdjustmentType[] }[] = [
  { title: 'Light', types: ['Exposure', 'Brilliance', 'Highlights', 'Shadows', 'Contrast', 'Brightness', 'BlackPoint'] },
  { title: 'Color', types: ['Saturation', 'Vibrance', 'Temperature', 'Tint'] },
  { title: 'Detail', types: ['Sharpening', 'Definition', 'NoiseReduction'] },
  { title: 'Effects', types: ['Clarity', 'Texture', 'Dehaze', 'Vignette', 'FilmGrain'] },
  { title: 'Depth', types: ['PortraitBlur'] },
];

const LABELS: Record<AdjustmentType, string> = {
  Exposure: 'Exposure', Brilliance: 'Brilliance', Highlights: 'Highlights',
  Shadows: 'Shadows', Contrast: 'Contrast', Brightness: 'Brightness',
  BlackPoint: 'Black Point', Saturation: 'Saturation', Vibrance: 'Vibrance',
  Temperature: 'Warmth', Tint: 'Tint', Sharpening: 'Sharpness',
  Definition: 'Definition', NoiseReduction: 'Noise Reduction', Vignette: 'Vignette',
  FilmGrain: 'Grain', Clarity: 'Clarity', Texture: 'Texture', Dehaze: 'Dehaze',
  PortraitBlur: 'Depth', BlurCenterX: 'Focus X', BlurCenterY: 'Focus Y',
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
            return (
              <div key={type} className="lr-slider" data-testid={`slider-${type}`}>
                <div className="lr-slider-header">
                  <span className="lr-label" onDoubleClick={() => onReset(type)} title="Double-click to reset">{LABELS[type]}</span>
                  <input
                    type="number"
                    className="lr-value-input"
                    min={min}
                    max={max}
                    step={1}
                    value={value}
                    onChange={e => {
                      const v = parseInt(e.target.value, 10);
                      if (!isNaN(v)) onAdjust(type, Math.max(min, Math.min(max, v)));
                    }}
                    data-testid={`value-input-${type}`}
                  />
                </div>
                <div className="lr-track">
                  {min < 0 && <div className="lr-center-mark" />}
                  <div className="lr-fill" style={
                    min < 0
                      ? { left: `${Math.min(pct, 50)}%`, width: `${Math.abs(pct - 50)}%` }
                      : { left: '0%', width: `${pct}%` }
                  } />
                  <input
                    type="range" min={min} max={max} step={1} value={value}
                    onChange={e => onAdjust(type, Number(e.target.value))}
                    onDoubleClick={() => onAdjust(type, 0)}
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
