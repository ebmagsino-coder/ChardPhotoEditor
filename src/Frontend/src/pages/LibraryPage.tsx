import { useState, useEffect, useCallback } from 'react';
import { photos as photosApi } from '../api/client';
import type { Photo } from '../types/domain';

interface Props {
  onOpenEditor: (photoId: string) => void;
}

export function LibraryPage({ onOpenEditor }: Props) {
  const [photoList, setPhotoList] = useState<Photo[]>([]);
  const [uploading, setUploading] = useState(false);
  const [uploadError, setUploadError] = useState<string | null>(null);

  const loadPhotos = useCallback(async () => {
    const list = await photosApi.list();
    setPhotoList(list);
  }, []);

  useEffect(() => { loadPhotos(); }, [loadPhotos]);

  const handleUpload = async (e: React.ChangeEvent<HTMLInputElement>) => {
    const file = e.target.files?.[0];
    if (!file) return;
    setUploading(true);
    setUploadError(null);
    try {
      await photosApi.upload(file);
      await loadPhotos();
    } catch (err) {
      // Without this the upload failed silently and the button just reset.
      setUploadError(err instanceof Error ? err.message : 'Upload failed. Please try again.');
    } finally {
      setUploading(false);
      e.target.value = '';
    }
  };

  const handleDelete = async (photoId: string) => {
    if (!confirm('Delete this photo?')) return;
    await photosApi.delete(photoId);
    await loadPhotos();
  };

  return (
    <div className="library-page" data-testid="library-page">
      <header>
        <h1>My Photos</h1>
        <label className="upload-btn" data-testid="upload-button">
          {uploading ? 'Uploading...' : '+ Upload Photo'}
          {/* HEIC is intentionally excluded — the renderer has no HEIF decoder. */}
          <input type="file" accept="image/jpeg,image/png,image/webp" onChange={handleUpload} hidden />
        </label>
      </header>

      {uploadError && (
        <p className="upload-error" role="alert" data-testid="upload-error">{uploadError}</p>
      )}

      {photoList.length === 0 ? (
        <p className="empty-state" data-testid="library-empty">No photos yet. Upload one to get started!</p>
      ) : (
        <div className="photo-grid" data-testid="photo-grid">
          {photoList.map(photo => (
            <div key={photo.photoId} className="photo-card" data-testid={`photo-card-${photo.photoId}`}>
              <img
                src={photosApi.thumbnail(photo.photoId)}
                alt={photo.originalFileName}
                onClick={() => onOpenEditor(photo.photoId)}
                data-testid={`photo-thumbnail-${photo.photoId}`}
              />
              <div className="photo-info">
                <span>{photo.originalFileName}</span>
                <button onClick={() => handleDelete(photo.photoId)} data-testid={`photo-delete-${photo.photoId}`}>🗑️</button>
              </div>
            </div>
          ))}
        </div>
      )}
    </div>
  );
}
