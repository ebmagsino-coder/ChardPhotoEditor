import { useState, useRef, useCallback, useEffect } from 'react';
import type { AspectRatioLock } from '../types/domain';

interface Props {
  onCrop: (x: number, y: number, width: number, height: number, aspectRatioLock: AspectRatioLock) => void;
  onRotate: () => void;
  onFlipH: () => void;
  onFlipV: () => void;
  currentRotation: number;
  flipHorizontal: boolean;
  flipVertical: boolean;
  imageWidth: number;
  imageHeight: number;
}

const RATIOS: { label: string; value: AspectRatioLock; ratio?: number }[] = [
  { label: 'Free', value: 'FreeForm' },
  { label: 'Original', value: 'Original' },
  { label: '1:1', value: 'Square', ratio: 1 },
  { label: '4:3', value: 'FourThree', ratio: 4 / 3 },
  { label: '16:9', value: 'SixteenNine', ratio: 16 / 9 },
];

export function CropTool({ onCrop, onRotate, onFlipH, onFlipV, currentRotation, flipHorizontal, flipVertical, imageWidth, imageHeight }: Props) {
  const containerRef = useRef<HTMLDivElement>(null);
  const [selectedRatio, setSelectedRatio] = useState<AspectRatioLock>('FreeForm');
  const [crop, setCrop] = useState({ x: 0, y: 0, w: imageWidth, h: imageHeight });
  const [dragging, setDragging] = useState<string | null>(null);
  const [dragStart, setDragStart] = useState({ mx: 0, my: 0, ox: 0, oy: 0, ow: 0, oh: 0 });

  // Scale factor: the visual overlay size vs. actual image pixels
  const maxDisplayW = 280;
  const scale = Math.min(maxDisplayW / imageWidth, 220 / imageHeight, 1);
  const displayW = imageWidth * scale;
  const displayH = imageHeight * scale;

  useEffect(() => {
    setCrop({ x: 0, y: 0, w: imageWidth, h: imageHeight });
  }, [imageWidth, imageHeight]);

  const toDisplay = (v: number) => v * scale;

  const handleMouseDown = useCallback((e: React.MouseEvent, handle: string) => {
    e.preventDefault();
    e.stopPropagation();
    setDragging(handle);
    setDragStart({ mx: e.clientX, my: e.clientY, ox: crop.x, oy: crop.y, ow: crop.w, oh: crop.h });
  }, [crop]);

  useEffect(() => {
    if (!dragging) return;

    const handleMouseMove = (e: MouseEvent) => {
      const dx = (e.clientX - dragStart.mx) / scale;
      const dy = (e.clientY - dragStart.my) / scale;

      let nx = dragStart.ox, ny = dragStart.oy, nw = dragStart.ow, nh = dragStart.oh;

      if (dragging === 'move') {
        nx = Math.max(0, Math.min(imageWidth - nw, dragStart.ox + dx));
        ny = Math.max(0, Math.min(imageHeight - nh, dragStart.oy + dy));
      } else if (dragging === 'se') {
        nw = Math.max(20, Math.min(imageWidth - nx, dragStart.ow + dx));
        nh = Math.max(20, Math.min(imageHeight - ny, dragStart.oh + dy));
        if (selectedRatio !== 'FreeForm' && selectedRatio !== 'Original') {
          const r = RATIOS.find(rr => rr.value === selectedRatio)?.ratio ?? 1;
          nh = Math.round(nw / r);
        }
      } else if (dragging === 'nw') {
        const ddx = Math.min(dx, dragStart.ow - 20);
        const ddy = Math.min(dy, dragStart.oh - 20);
        nx = dragStart.ox + ddx;
        ny = dragStart.oy + ddy;
        nw = dragStart.ow - ddx;
        nh = dragStart.oh - ddy;
      }

      nx = Math.max(0, nx);
      ny = Math.max(0, ny);
      nw = Math.min(nw, imageWidth - nx);
      nh = Math.min(nh, imageHeight - ny);

      setCrop({ x: Math.round(nx), y: Math.round(ny), w: Math.round(nw), h: Math.round(nh) });
    };

    const handleMouseUp = () => setDragging(null);

    window.addEventListener('mousemove', handleMouseMove);
    window.addEventListener('mouseup', handleMouseUp);
    return () => {
      window.removeEventListener('mousemove', handleMouseMove);
      window.removeEventListener('mouseup', handleMouseUp);
    };
  }, [dragging, dragStart, scale, imageWidth, imageHeight, selectedRatio]);

  const handleRatioChange = (ratio: typeof RATIOS[0]) => {
    setSelectedRatio(ratio.value);
    if (ratio.ratio) {
      const newW = Math.min(crop.w, imageWidth - crop.x);
      const newH = Math.round(newW / ratio.ratio);
      if (newH <= imageHeight - crop.y) {
        setCrop(c => ({ ...c, w: newW, h: newH }));
      } else {
        const h2 = Math.min(crop.h, imageHeight - crop.y);
        setCrop(c => ({ ...c, w: Math.round(h2 * ratio.ratio!), h: h2 }));
      }
    }
  };

  const handleApply = () => {
    onCrop(crop.x, crop.y, crop.w, crop.h, selectedRatio);
  };

  return (
    <div className="crop-tool-v2" data-testid="crop-tool">
      {/* Visual crop overlay - iPhone-style */}
      <div className="crop-preview" ref={containerRef} style={{ width: displayW, height: displayH }} data-testid="crop-preview">
        {/* Darkened outside area */}
        <div className="crop-overlay-top" style={{ height: toDisplay(crop.y) }} />
        <div className="crop-overlay-bottom" style={{ height: displayH - toDisplay(crop.y + crop.h), top: toDisplay(crop.y + crop.h) }} />
        <div className="crop-overlay-left" style={{ top: toDisplay(crop.y), height: toDisplay(crop.h), width: toDisplay(crop.x) }} />
        <div className="crop-overlay-right" style={{ top: toDisplay(crop.y), height: toDisplay(crop.h), left: toDisplay(crop.x + crop.w), width: displayW - toDisplay(crop.x + crop.w) }} />

        {/* Active crop area */}
        <div
          className="crop-box"
          style={{ left: toDisplay(crop.x), top: toDisplay(crop.y), width: toDisplay(crop.w), height: toDisplay(crop.h) }}
          onMouseDown={e => handleMouseDown(e, 'move')}
          data-testid="crop-box"
        >
          {/* Grid lines (rule of thirds) */}
          <div className="crop-grid">
            <div className="grid-line-h" style={{ top: '33.33%' }} />
            <div className="grid-line-h" style={{ top: '66.66%' }} />
            <div className="grid-line-v" style={{ left: '33.33%' }} />
            <div className="grid-line-v" style={{ left: '66.66%' }} />
          </div>
          {/* Corner handles */}
          <div className="crop-handle nw" onMouseDown={e => handleMouseDown(e, 'nw')} />
          <div className="crop-handle ne" />
          <div className="crop-handle sw" />
          <div className="crop-handle se" onMouseDown={e => handleMouseDown(e, 'se')} />
        </div>
      </div>

      {/* Size info */}
      <div className="crop-info">{crop.w} × {crop.h}</div>

      {/* Aspect ratio chips */}
      <div className="crop-ratios">
        {RATIOS.map(r => (
          <button key={r.value} className={`ratio-chip ${selectedRatio === r.value ? 'active' : ''}`}
            onClick={() => handleRatioChange(r)} data-testid={`ratio-${r.value}`}>
            {r.label}
          </button>
        ))}
      </div>

      {/* Rotate/Flip - compact row like iPhone */}
      <div className="crop-transforms">
        <button onClick={onRotate} data-testid="crop-rotate-btn" title={`Rotation: ${currentRotation}°`}>⟳</button>
        <button onClick={onFlipH} className={flipHorizontal ? 'active' : ''} data-testid="crop-flip-h-btn">↔</button>
        <button onClick={onFlipV} className={flipVertical ? 'active' : ''} data-testid="crop-flip-v-btn">↕</button>
      </div>

      <button className="crop-apply-btn" onClick={handleApply} data-testid="apply-crop-btn">Apply Crop</button>
    </div>
  );
}
