// @vitest-environment jsdom
import { fireEvent, render, screen, waitFor } from '@testing-library/react';
import { beforeEach, describe, expect, it, vi } from 'vitest';
import { presets } from '../api/client';
import { PresetGallery } from './PresetGallery';

vi.mock('../api/client', () => ({
  presets: {
    list: vi.fn(),
    exportUrl: vi.fn(),
    delete: vi.fn(),
  },
}));

const catalog = [
  {
    presetId: '11111111-1111-1111-1111-111111111111',
    name: 'Clean Pop',
    isBuiltIn: true,
    ownerUserId: null,
    adjustmentValues: { Contrast: 10 },
  },
  {
    presetId: '77777777-7777-7777-7777-777777777702',
    name: 'Tokyo Neon',
    isBuiltIn: true,
    ownerUserId: null,
    adjustmentValues: { Contrast: 30 },
  },
];

describe('PresetGallery', () => {
  beforeEach(() => {
    vi.clearAllMocks();
    vi.mocked(presets.list).mockResolvedValue(catalog);
  });

  it('renders stable text-only built-in chips and applies the selected preset', async () => {
    const onApply = vi.fn();
    const { container } = render(
      <PresetGallery
        appliedPresetName={null}
        presetIntensity={100}
        onApply={onApply}
        onIntensityChange={vi.fn()}
        onSave={vi.fn()}
        onImport={vi.fn()}
      />,
    );

    await waitFor(() => expect(screen.getByText('Tokyo Neon')).toBeTruthy());
    expect(container.querySelector('img')).toBeNull();
    fireEvent.click(screen.getByText('Clean Pop'));
    expect(onApply).toHaveBeenCalledWith('11111111-1111-1111-1111-111111111111');
  });

  it('shows and updates the 0-100 intensity control for an applied preset', async () => {
    const onIntensityChange = vi.fn();
    render(
      <PresetGallery
        appliedPresetName="Clean Pop"
        presetIntensity={50}
        onApply={vi.fn()}
        onIntensityChange={onIntensityChange}
        onSave={vi.fn()}
        onImport={vi.fn()}
      />,
    );

    const slider = screen.getByTestId('preset-intensity-slider');
    fireEvent.change(slider, { target: { value: '75' } });
    expect(onIntensityChange).toHaveBeenCalledWith(75);
  });
});
