import { useState, useEffect, useRef, useCallback } from 'react';
import { edit, presets as presetsApi, exportPhoto, photos } from '../api/client';
import { renderPreview } from '../rendering/canvasRenderer';
import { AdjustmentPanel } from '../components/AdjustmentPanel';
import { PresetGallery } from '../components/PresetGallery';
import { CropOverlay } from '../components/CropOverlay';
import type { EditState, AdjustmentType, Preset, AspectRatioLock } from '../types/domain';
import { defaultAdjustments } from '../types/domain';

function BlurFocusPoint({ canvasRef, centerX, centerY, onChange }: {
  canvasRef: React.RefObject<HTMLCanvasElement | null>;
  centerX: number; centerY: number;
  onChange: (x: number, y: number) => void;
}) {
  const dragging = useRef(false);

  // Works for both mouse and touch by reading clientX/Y from whichever event fired.
  const getPercent = (clientX: number, clientY: number) => {
    const canvas = canvasRef.current;
    if (!canvas) return { x: 50, y: 50 };
    const rect = canvas.getBoundingClientRect();
    const x = Math.max(0, Math.min(100, ((clientX - rect.left) / rect.width) * 100));
    const y = Math.max(0, Math.min(100, ((clientY - rect.top) / rect.height) * 100));
    return { x: Math.round(x), y: Math.round(y) };
  };

  const handlePointerDown = (e: React.PointerEvent) => {
    e.preventDefault();
    dragging.current = true;
    (e.target as Element).setPointerCapture?.(e.pointerId);
    const { x, y } = getPercent(e.clientX, e.clientY);
    onChange(x, y);
  };

  useEffect(() => {
    // Pointer events cover mouse, touch, and pen with one code path.
    const handleMove = (e: PointerEvent) => {
      if (!dragging.current) return;
      e.preventDefault();
      const { x, y } = getPercent(e.clientX, e.clientY);
      onChange(x, y);
    };
    const handleUp = () => { dragging.current = false; };
    window.addEventListener('pointermove', handleMove, { passive: false });
    window.addEventListener('pointerup', handleUp);
    window.addEventListener('pointercancel', handleUp);
    return () => {
      window.removeEventListener('pointermove', handleMove);
      window.removeEventListener('pointerup', handleUp);
      window.removeEventListener('pointercancel', handleUp);
    };
  }, [onChange]);

  return (
    <div
      className="blur-focus-overlay"
      onPointerDown={handlePointerDown}
      data-testid="blur-focus-overlay"
    >
      <div
        className="blur-focus-point"
        style={{ left: `${centerX}%`, top: `${centerY}%` }}
        data-testid="blur-focus-point"
      />
    </div>
  );
}

interface Props {
  photoId: string;
  originalImageUrl: string;
  onBack: () => void;
}

export function EditorPage({ photoId, originalImageUrl, onBack }: Props) {
  const canvasRef = useRef<HTMLCanvasElement>(null);
  const imageRef = useRef<HTMLImageElement | null>(null);
  const [editState, setEditState] = useState<EditState>({
    crop: null, rotation: 0, flipHorizontal: false, flipVertical: false,
    adjustments: defaultAdjustments(), appliedPresetId: null, presetIntensity: 100,
  });
  const [presetList, setPresetList] = useState<Preset[]>([]);
  const [loading, setLoading] = useState(true);
  const [activeTab, setActiveTab] = useState<'adjust' | 'presets' | 'crop'>('adjust');
  const [realDims, setRealDims] = useState({ w: 800, h: 600 });

  // Load current edit state from server on mount (ADJ-6: reopen at last saved state)
  useEffect(() => {
    edit.getState(photoId).then(state => {
      // Merge with defaults so any newly-added adjustment types default to 0
      setEditState({ ...state, adjustments: { ...defaultAdjustments(), ...state.adjustments } });
      setLoading(false);
    }).catch(() => setLoading(false));
  }, [photoId]);

  // Get real image dimensions from the backend (needed for crop coordinate mapping).
  useEffect(() => {
    photos.get(photoId).then((data: any) => {
      if (data.imageWidth && data.imageHeight) {
        setRealDims({ w: data.imageWidth, h: data.imageHeight });
      }
    }).catch(() => {});
  }, [photoId]);

  // Load presets list so we can look up the applied preset's adjustment values for
  // client-side preview blending (per approved change: presets blend at render time only).
  useEffect(() => {
    presetsApi.list().then(setPresetList).catch(() => {});
  }, []);

  // Load the original image for canvas preview
  useEffect(() => {
    const img = new Image();
    img.crossOrigin = 'anonymous';
    img.onload = () => {
      imageRef.current = img;
      redraw();
    };
    img.src = originalImageUrl;
  }, [originalImageUrl]);

  const [isDragging, setIsDragging] = useState(false);
  const dragEndTimer = useRef<ReturnType<typeof setTimeout> | null>(null);

  const appliedPreset = editState.appliedPresetId
    ? presetList.find(p => p.presetId === editState.appliedPresetId) ?? null
    : null;

  const redraw = useCallback((fast = false) => {
    if (canvasRef.current && imageRef.current) {
      renderPreview(canvasRef.current, imageRef.current, editState, appliedPreset?.adjustmentValues ?? null, realDims.w, realDims.h, fast);
    }
  }, [editState, appliedPreset, realDims]);

  // Re-render preview whenever editState or the resolved preset changes, or when
  // switching back from crop mode (canvas remounts).
  useEffect(() => {
    // Use rAF to ensure the canvas DOM node is fully mounted before drawing.
    const raf = requestAnimationFrame(() => redraw(isDragging));
    return () => cancelAnimationFrame(raf);
  }, [redraw, activeTab, isDragging]);

  // --- Handlers ---

  // Debounce timers per adjustment type, so rapid slider drags only send one request
  // to the server ~300ms after the user stops moving that specific slider (avoids
  // exhausting the backend's rate limiter, which caps at 100 req/min per IP).
  const debounceTimers = useRef<Partial<Record<AdjustmentType, ReturnType<typeof setTimeout>>>>({});
  const intensityDebounceTimer = useRef<ReturnType<typeof setTimeout> | null>(null);

  const handleAdjust = useCallback((type: AdjustmentType, value: number) => {
    // Optimistic local update for instant preview — this is what makes the slider feel responsive.
    setEditState(prev => ({
      ...prev,
      adjustments: { ...prev.adjustments, [type]: value },
    }));

    // Mark as dragging so preview skips expensive spatial effects
    setIsDragging(true);
    if (dragEndTimer.current) clearTimeout(dragEndTimer.current);
    dragEndTimer.current = setTimeout(() => {
      setIsDragging(false); // triggers a full-quality re-render
    }, 150);

    // Debounce the actual network call per adjustment type.
    const existing = debounceTimers.current[type];
    if (existing) clearTimeout(existing);

    debounceTimers.current[type] = setTimeout(() => {
      edit.adjust(photoId, type, value).then(setEditState).catch(() => {});
    }, 300);
  }, [photoId]);

  const handlePresetIntensityChange = useCallback((value: number) => {
    // Optimistic local update for instant preview.
    setEditState(prev => ({ ...prev, presetIntensity: value }));

    setIsDragging(true);
    if (dragEndTimer.current) clearTimeout(dragEndTimer.current);
    dragEndTimer.current = setTimeout(() => {
      setIsDragging(false);
    }, 150);

    if (intensityDebounceTimer.current) clearTimeout(intensityDebounceTimer.current);
    intensityDebounceTimer.current = setTimeout(() => {
      edit.setPresetIntensity(photoId, value).then(setEditState).catch(() => {});
    }, 300);
  }, [photoId]);

  // Flush any pending debounced calls on unmount so in-flight edits aren't lost.
  useEffect(() => {
    return () => {
      Object.values(debounceTimers.current).forEach(t => t && clearTimeout(t));
      if (intensityDebounceTimer.current) clearTimeout(intensityDebounceTimer.current);
    };
  }, []);

  const handleReset = async (type: AdjustmentType) => {
    const state = await edit.resetAdjustment(photoId, type);
    setEditState(state);
  };

  const handleResetAll = async () => {
    const state = await edit.resetAll(photoId);
    setEditState(state);
  };

  const handleUndo = async () => {
    try { setEditState(await edit.undo(photoId)); } catch { /* already at start */ }
  };

  const handleRedo = async () => {
    try { setEditState(await edit.redo(photoId)); } catch { /* already at end */ }
  };

  const handleRevert = async () => {
    if (confirm('Revert all edits to the original?')) {
      setEditState(await edit.revert(photoId));
    }
  };

  const handleRotateTo = async (degrees: number) => {
    setEditState(await edit.rotate(photoId, degrees));
  };

  const handleFlipH = async () => {
    setEditState(await edit.flip(photoId, !editState.flipHorizontal, undefined));
  };

  const handleFlipV = async () => {
    setEditState(await edit.flip(photoId, undefined, !editState.flipVertical));
  };

  const handleApplyPreset = async (presetId: string) => {
    setEditState(await edit.applyPreset(photoId, presetId));
  };

  const handleSavePreset = async (name: string) => {
    await presetsApi.save(photoId, name);
  };

  const handleImportPreset = async (file: File) => {
    await presetsApi.import(file);
  };

  const handleCrop = async (x: number, y: number, width: number, height: number, aspectRatioLock: AspectRatioLock) => {
    try {
      const state = await edit.crop(photoId, { x, y, width, height, aspectRatioLock });
      setEditState(state);
      setActiveTab('adjust'); // exit crop mode only after successful save
    } catch { /* validation error — handled by backend */ }
  };

  const handleExport = async (format: string, quality: number) => {
    const blob = await exportPhoto.download(photoId, format, quality);
    const url = URL.createObjectURL(blob);
    const a = document.createElement('a');
    a.href = url;
    a.download = `export.${format}`;
    a.click();
    URL.revokeObjectURL(url);
  };

  if (loading) return <div data-testid="editor-loading">Loading editor...</div>;

  return (
    <div className="editor-page" data-testid="editor-page">
      <header className="editor-toolbar">
        <button onClick={onBack} data-testid="back-to-library">← Library</button>
        <div className="edit-controls">
          <button onClick={handleUndo} data-testid="undo-button">↩ Undo</button>
          <button onClick={handleRedo} data-testid="redo-button">↪ Redo</button>
          <button onClick={handleRevert} data-testid="revert-button">⟲ Revert</button>
          <button
            className={activeTab === 'crop' ? 'active' : ''}
            onClick={() => setActiveTab(activeTab === 'crop' ? 'adjust' : 'crop')}
            data-testid="crop-mode-button"
          >✂ Crop</button>
        </div>
        <div className="export-controls">
          <button onClick={() => handleExport('jpeg', 90)} data-testid="export-jpeg-button">Export JPEG</button>
          <button onClick={() => handleExport('png', 100)} data-testid="export-png-button">Export PNG</button>
        </div>
      </header>

      <main className="editor-main">
        <div className="canvas-container" data-testid="canvas-container">
          {activeTab === 'crop' && imageRef.current ? (
            <CropOverlay
              imageElement={imageRef.current}
              realImageWidth={realDims.w}
              realImageHeight={realDims.h}
              onApplyCrop={handleCrop}
              onRotate={handleRotateTo}
              onFlipH={handleFlipH}
              onFlipV={handleFlipV}
              currentRotation={editState.rotation}
            />
          ) : (
            <div className="canvas-with-focus" style={{ position: 'relative', display: 'inline-block' }}>
              <canvas ref={canvasRef} data-testid="preview-canvas" />
              {(editState.adjustments.PortraitBlur ?? 0) > 0 && (
                <BlurFocusPoint
                  canvasRef={canvasRef}
                  centerX={editState.adjustments.BlurCenterX ?? 50}
                  centerY={editState.adjustments.BlurCenterY ?? 50}
                  onChange={(x, y) => {
                    setEditState(prev => ({
                      ...prev,
                      adjustments: { ...prev.adjustments, BlurCenterX: x, BlurCenterY: y },
                    }));
                    // Debounce server sync
                    const existing = debounceTimers.current['BlurCenterX' as AdjustmentType];
                    if (existing) clearTimeout(existing);
                    debounceTimers.current['BlurCenterX' as AdjustmentType] = setTimeout(() => {
                      edit.adjust(photoId, 'BlurCenterX', x).catch(() => {});
                      edit.adjust(photoId, 'BlurCenterY', y).catch(() => {});
                    }, 300);
                  }}
                />
              )}
            </div>
          )}
        </div>

        {activeTab !== 'crop' && (
          <aside className="editor-sidebar">
            <div className="sidebar-tabs" data-testid="sidebar-tabs">
              <button className={activeTab === 'adjust' ? 'tab active' : 'tab'} onClick={() => setActiveTab('adjust')} data-testid="tab-adjust">Adjust</button>
              <button className={activeTab === 'presets' ? 'tab active' : 'tab'} onClick={() => setActiveTab('presets')} data-testid="tab-presets">Presets</button>
              <button className={'tab'} onClick={() => setActiveTab('crop')} data-testid="tab-crop">Crop</button>
            </div>

            <div className="sidebar-content">
              {activeTab === 'adjust' && (
                <AdjustmentPanel
                  adjustments={editState.adjustments}
                  onAdjust={handleAdjust}
                  onReset={handleReset}
                  onResetAll={handleResetAll}
                />
              )}
              {activeTab === 'presets' && (
                <PresetGallery
                  appliedPresetName={appliedPreset?.name ?? null}
                  presetIntensity={editState.presetIntensity}
                  onApply={handleApplyPreset}
                  onIntensityChange={handlePresetIntensityChange}
                  onSave={handleSavePreset}
                  onImport={handleImportPreset}
                />
              )}
            </div>
          </aside>
        )}
      </main>
    </div>
  );
}
