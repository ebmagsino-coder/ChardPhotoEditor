import { useState, useRef, useEffect, useCallback } from 'react';
import type { AspectRatioLock } from '../types/domain';

interface Props {
  imageElement: HTMLImageElement;
  realImageWidth: number;
  realImageHeight: number;
  onApplyCrop: (x: number, y: number, w: number, h: number, ratio: AspectRatioLock) => void;
  onRotate: (degrees: number) => void;
  onFlipH: () => void;
  onFlipV: () => void;
  currentRotation: number;
}

type Orientation = 'landscape' | 'portrait';

const RATIOS = [
  { label: '1:1', ratio: 1 },
  { label: '4:3', ratio: 4 / 3 },
  { label: '16:9', ratio: 16 / 9 },
  { label: '3:2', ratio: 3 / 2 },
];

export function CropOverlay({ imageElement, realImageWidth, onApplyCrop, onRotate, onFlipH, onFlipV, currentRotation }: Props) {
  const containerRef = useRef<HTMLDivElement>(null);
  const canvasRef = useRef<HTMLCanvasElement>(null);

  // Display sizing: fit image into available space
  const maxW = 600, maxH = 450;
  const imgW = imageElement.naturalWidth || imageElement.width;
  const imgH = imageElement.naturalHeight || imageElement.height;
  const scale = Math.min(maxW / imgW, maxH / imgH, 1);
  const dw = Math.round(imgW * scale);
  const dh = Math.round(imgH * scale);

  const [isFree, setIsFree] = useState(true);
  const [ratioIdx, setRatioIdx] = useState(0);
  const [orient, setOrient] = useState<Orientation>('landscape');
  const [box, setBox] = useState({ x: 0, y: 0, w: dw, h: dh });
  const [dragging, setDragging] = useState<{ handle: string; sx: number; sy: number; sb: typeof box } | null>(null);
  const [rotAngle, setRotAngle] = useState(currentRotation);

  const getActiveRatio = useCallback(() => {
    if (isFree) return null;
    const r = RATIOS[ratioIdx].ratio;
    return orient === 'portrait' ? 1 / r : r;
  }, [isFree, ratioIdx, orient]);

  // Compute the maximum inscribed rectangle that fits within the rotated image
  // with NO white space (all pixels inside the crop are actual image content).
  // This is the standard "largest axis-aligned rectangle inside a rotated rectangle" formula.
  function getMaxCropInRotatedImage(imgW: number, imgH: number, angleDeg: number) {
    const a = Math.abs(angleDeg * Math.PI / 180);
    if (a === 0) return { maxW: imgW, maxH: imgH };

    const sinA = Math.abs(Math.sin(a));
    const cosA = Math.abs(Math.cos(a));

    // For a WxH rectangle rotated by angle a, the largest inscribed axis-aligned
    // rectangle (that fits entirely within the rotated content) has dimensions:
    let maxW: number, maxH: number;

    if (imgW <= imgH) {
      // Width is the limiting dimension
      maxW = imgW * cosA - imgW * sinA * sinA / cosA;
      maxH = imgW * sinA * cosA / cosA;
      // Use the general formula
      // Largest rect inscribed in the overlap of original and rotated bounds
      if (2 * sinA * cosA !== 0) {
        maxW = (imgW * cosA - imgH * sinA) / (cosA * cosA - sinA * sinA);
        maxH = (imgH * cosA - imgW * sinA) / (cosA * cosA - sinA * sinA);

        if (maxW <= 0 || maxH <= 0) {
          // Angle too large for the aspect ratio — fall back to simpler formula
          maxW = imgW * cosA * cosA;
          maxH = imgH * cosA * cosA;
        }
      } else {
        maxW = imgW;
        maxH = imgH;
      }
    } else {
      // Swap and compute
      const tmp = getMaxCropInRotatedImage(imgH, imgW, angleDeg);
      maxW = tmp.maxH;
      maxH = tmp.maxW;
    }

    return { maxW: Math.max(30, Math.floor(Math.abs(maxW))), maxH: Math.max(30, Math.floor(Math.abs(maxH))) };
  }

  // Only recompute the crop box when rotation angle or active ratio changes
  // (NOT during drags or other state changes that shouldn't reset the box position).
  const prevRotRef = useRef(rotAngle);
  const prevRatioRef = useRef(getActiveRatio());

  useEffect(() => {
    const ratioChanged = prevRatioRef.current !== getActiveRatio();
    const rotChanged = prevRotRef.current !== rotAngle;
    prevRotRef.current = rotAngle;
    prevRatioRef.current = getActiveRatio();

    if (!ratioChanged && !rotChanged) return;

    const { maxW, maxH } = getMaxCropInRotatedImage(dw, dh, rotAngle);
    const r = getActiveRatio();

    let cropW = maxW, cropH = maxH;
    if (r) {
      cropW = maxW;
      cropH = Math.round(cropW / r);
      if (cropH > maxH) {
        cropH = maxH;
        cropW = Math.round(cropH * r);
      }
    }

    cropW = Math.min(cropW, maxW);
    cropH = Math.min(cropH, maxH);
    const cx = Math.round((dw - cropW) / 2);
    const cy = Math.round((dh - cropH) / 2);
    setBox({ x: cx, y: cy, w: cropW, h: cropH });
  }, [rotAngle, dw, dh, getActiveRatio]);

  useEffect(() => { setRotAngle(currentRotation); }, [currentRotation]);

  // Draw the crop canvas
  useEffect(() => {
    const cv = canvasRef.current;
    if (!cv) return;
    cv.width = dw; cv.height = dh;
    const ctx = cv.getContext('2d')!;

    // Draw image with rotation applied
    ctx.save();
    ctx.translate(dw / 2, dh / 2);
    ctx.rotate((rotAngle * Math.PI) / 180);
    ctx.drawImage(imageElement, -dw / 2, -dh / 2, dw, dh);
    ctx.restore();

    // Dark overlay outside crop
    ctx.fillStyle = 'rgba(0,0,0,0.55)';
    ctx.fillRect(0, 0, dw, box.y); // top
    ctx.fillRect(0, box.y + box.h, dw, dh - box.y - box.h); // bottom
    ctx.fillRect(0, box.y, box.x, box.h); // left
    ctx.fillRect(box.x + box.w, box.y, dw - box.x - box.w, box.h); // right

    // Border
    ctx.strokeStyle = '#fff';
    ctx.lineWidth = 2;
    ctx.strokeRect(box.x, box.y, box.w, box.h);

    // Grid (rule of thirds)
    ctx.strokeStyle = 'rgba(255,255,255,0.3)';
    ctx.lineWidth = 1;
    for (let i = 1; i <= 2; i++) {
      const gy = box.y + (box.h / 3) * i;
      ctx.beginPath(); ctx.moveTo(box.x, gy); ctx.lineTo(box.x + box.w, gy); ctx.stroke();
      const gx = box.x + (box.w / 3) * i;
      ctx.beginPath(); ctx.moveTo(gx, box.y); ctx.lineTo(gx, box.y + box.h); ctx.stroke();
    }

    // Corner handles
    const hs = 12;
    ctx.fillStyle = '#fff';
    ctx.shadowColor = 'rgba(0,0,0,0.4)'; ctx.shadowBlur = 3;
    [[box.x - 2, box.y - 2], [box.x + box.w - hs + 2, box.y - 2],
     [box.x - 2, box.y + box.h - hs + 2], [box.x + box.w - hs + 2, box.y + box.h - hs + 2]]
      .forEach(([hx, hy]) => ctx.fillRect(hx, hy, hs, hs));
    ctx.shadowBlur = 0;
  }, [imageElement, dw, dh, box, rotAngle]);

  // Hit detection for handles
  const getHandle = (cx: number, cy: number): string => {
    const m = 16;
    const { x, y, w, h } = box;
    if (cx >= x - m && cx <= x + m && cy >= y - m && cy <= y + m) return 'nw';
    if (cx >= x + w - m && cx <= x + w + m && cy >= y - m && cy <= y + m) return 'ne';
    if (cx >= x - m && cx <= x + m && cy >= y + h - m && cy <= y + h + m) return 'sw';
    if (cx >= x + w - m && cx <= x + w + m && cy >= y + h - m && cy <= y + h + m) return 'se';
    if (cx >= x && cx <= x + w && cy >= y && cy <= y + h) return 'move';
    return '';
  };

  const getCanvasCoords = (e: React.MouseEvent) => {
    const cv = canvasRef.current!;
    const rect = cv.getBoundingClientRect();
    return { cx: e.clientX - rect.left, cy: e.clientY - rect.top };
  };

  const handleMouseDown = (e: React.MouseEvent) => {
    const { cx, cy } = getCanvasCoords(e);
    const handle = getHandle(cx, cy);
    if (!handle) return;
    e.preventDefault();
    setDragging({ handle, sx: e.clientX, sy: e.clientY, sb: { ...box } });
  };

  useEffect(() => {
    if (!dragging) return;
    const onMove = (e: MouseEvent) => {
      const dx = e.clientX - dragging.sx;
      const dy = e.clientY - dragging.sy;
      const s = dragging.sb;
      let nx = s.x, ny = s.y, nw = s.w, nh = s.h;
      const r = getActiveRatio();
      const { maxW, maxH } = getMaxCropInRotatedImage(dw, dh, rotAngle);

      if (dragging.handle === 'move') {
        nx = s.x + dx; ny = s.y + dy;
      } else {
        if (dragging.handle.includes('e')) nw = s.w + dx;
        if (dragging.handle.includes('w')) { nw = s.w - dx; nx = s.x + dx; }
        if (dragging.handle.includes('s')) nh = s.h + dy;
        if (dragging.handle.includes('n')) { nh = s.h - dy; ny = s.y + dy; }
        if (r) {
          if (dragging.handle.includes('e') || dragging.handle.includes('w')) {
            nh = Math.round(nw / r);
            if (dragging.handle.includes('n')) ny = s.y + s.h - nh;
          } else {
            nw = Math.round(nh * r);
            if (dragging.handle.includes('w')) nx = s.x + s.w - nw;
          }
        }
      }

      // Clamp to max inscribed area (no white space)
      nw = Math.max(30, Math.min(nw, maxW)); nh = Math.max(30, Math.min(nh, maxH));
      // Center constraints: box must stay within the inscribed rect centered in canvas
      const minX = Math.round((dw - maxW) / 2);
      const minY = Math.round((dh - maxH) / 2);
      nx = Math.max(minX, Math.min(nx, minX + maxW - nw));
      ny = Math.max(minY, Math.min(ny, minY + maxH - nh));

      setBox({ x: Math.round(nx), y: Math.round(ny), w: Math.round(nw), h: Math.round(nh) });
    };
    const onUp = () => setDragging(null);
    window.addEventListener('mousemove', onMove);
    window.addEventListener('mouseup', onUp);
    return () => { window.removeEventListener('mousemove', onMove); window.removeEventListener('mouseup', onUp); };
  }, [dragging, dw, dh, getActiveRatio]);

  const handleApply = () => {
    // Convert display coords to real image coords.
    // Display is dw×dh, real image is realImageWidth×realImageHeight.
    const scaleToReal = realImageWidth / dw;
    const ix = Math.round(box.x * scaleToReal);
    const iy = Math.round(box.y * scaleToReal);
    const iw = Math.round(box.w * scaleToReal);
    const ih = Math.round(box.h * scaleToReal);
    const ratioVal: AspectRatioLock = isFree ? 'FreeForm' : (RATIOS[ratioIdx].ratio === 1 ? 'Square' : 'FreeForm');
    onApplyCrop(ix, iy, iw, ih, ratioVal);
    // Note: onDone is NOT called here — EditorPage's handleCrop switches tabs after the async save completes.
  };

  const handleRotCommit = () => { onRotate(rotAngle); };

  return (
    <div className="crop-live-container" ref={containerRef}>
      <canvas
        ref={canvasRef}
        className="crop-canvas"
        style={{ width: dw, height: dh, cursor: dragging ? 'grabbing' : 'crosshair' }}
        onMouseDown={handleMouseDown}
        data-testid="crop-canvas"
      />

      <div className="crop-live-controls">
        <div className="crop-live-ratios">
          <button className={`cr-chip ${isFree ? 'active' : ''}`} onClick={() => setIsFree(true)}>Free</button>
          {RATIOS.map((r, i) => (
            <button key={r.label} className={`cr-chip ${!isFree && ratioIdx === i ? 'active' : ''}`}
              onClick={() => { setIsFree(false); setRatioIdx(i); }}>{r.label}</button>
          ))}
          <button className="cr-chip cr-orient" onClick={() => setOrient(o => o === 'landscape' ? 'portrait' : 'landscape')}
            title={orient === 'landscape' ? 'Switch to portrait' : 'Switch to landscape'}>
            {orient === 'landscape' ? '⬛' : '⬜'}
          </button>
        </div>

        <div className="crop-live-rotation">
          <span className="rot-label">{rotAngle}°</span>
          <input type="range" min={-45} max={45} step={0.5} value={rotAngle}
            onChange={e => setRotAngle(Number(e.target.value))}
            onMouseUp={handleRotCommit} onTouchEnd={handleRotCommit}
            className="rot-dial" data-testid="rotation-dial" />
        </div>

        <div className="crop-live-actions">
          <button onClick={onFlipH} className="cr-icon-btn" data-testid="crop-flip-h">↔</button>
          <button onClick={onFlipV} className="cr-icon-btn" data-testid="crop-flip-v">↕</button>
          <button onClick={handleApply} className="cr-apply" data-testid="crop-apply">Done</button>
        </div>
      </div>
    </div>
  );
}
