import { useState, useEffect } from 'react';
import { presets as presetsApi } from '../api/client';
import type { Preset } from '../types/domain';

interface Props {
  appliedPresetName: string | null;
  presetIntensity: number;
  onApply: (presetId: string) => void;
  onIntensityChange: (value: number) => void;
  onSave: (name: string) => void;
  onImport: (file: File) => void;
}

export function PresetGallery({
  appliedPresetName, presetIntensity, onApply, onIntensityChange, onSave, onImport,
}: Props) {
  const [presetList, setPresetList] = useState<Preset[]>([]);
  const [saveName, setSaveName] = useState('');

  useEffect(() => {
    presetsApi.list().then(setPresetList).catch(() => {});
  }, []);

  const handleExport = (presetId: string) => {
    window.open(presetsApi.exportUrl(presetId), '_blank');
  };

  const handleDelete = async (presetId: string) => {
    if (!confirm('Delete this preset?')) return;
    await presetsApi.delete(presetId);
    setPresetList(prev => prev.filter(p => p.presetId !== presetId));
  };

  const handleImport = (e: React.ChangeEvent<HTMLInputElement>) => {
    const file = e.target.files?.[0];
    if (file) onImport(file);
    e.target.value = '';
  };

  const handleSave = () => {
    if (saveName.trim()) {
      onSave(saveName.trim());
      setSaveName('');
    }
  };

  const builtIn = presetList.filter(p => p.isBuiltIn);
  const custom = presetList.filter(p => !p.isBuiltIn);

  return (
    <div className="preset-gallery" data-testid="preset-gallery">
      {appliedPresetName && (
        <div className="preset-intensity" data-testid="preset-intensity-row">
          <label>{appliedPresetName}</label>
          <input
            type="range" min={0} max={100} step={1} value={presetIntensity}
            onChange={e => onIntensityChange(Number(e.target.value))}
            data-testid="preset-intensity-slider"
          />
          <span className="slider-value">{presetIntensity}</span>
        </div>
      )}

      <div className="preset-all-chips" data-testid="all-presets">
        {builtIn.map(p => (
          <button key={p.presetId} onClick={() => onApply(p.presetId)}
            className="preset-chip" data-testid={`preset-${p.presetId}`}>
            {p.name}
          </button>
        ))}
        {custom.map(p => (
          <button key={p.presetId} onClick={() => onApply(p.presetId)}
            className="preset-chip preset-chip-custom" data-testid={`preset-${p.presetId}`}>
            {p.name}
            <span className="chip-actions">
              <span onClick={(e) => { e.stopPropagation(); handleExport(p.presetId); }} title="Export">⬇</span>
              <span onClick={(e) => { e.stopPropagation(); handleDelete(p.presetId); }} title="Delete">✕</span>
            </span>
          </button>
        ))}
      </div>

      <div className="preset-bottom-actions">
        <div className="save-preset">
          <input placeholder="Preset name" value={saveName} onChange={e => setSaveName(e.target.value)}
            data-testid="save-preset-name" />
          <button onClick={handleSave} data-testid="save-preset-button">Save</button>
        </div>
        <label className="import-btn" data-testid="import-preset-button">
          Import
          <input type="file" accept=".json" onChange={handleImport} hidden />
        </label>
      </div>
    </div>
  );
}
