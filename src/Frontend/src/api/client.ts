import type { EditState, Photo, Preset, AdjustmentType, CropRegion } from '../types/domain';

const BASE = '/api';

let authToken: string | null = null;

export function setAuthToken(token: string | null) {
  authToken = token;
}

async function request<T>(path: string, options: RequestInit = {}): Promise<T> {
  const headers: Record<string, string> = {
    ...(options.headers as Record<string, string> || {}),
  };
  if (authToken) headers['Authorization'] = `Bearer ${authToken}`;
  if (options.body && !(options.body instanceof FormData)) {
    headers['Content-Type'] = 'application/json';
  }

  const res = await fetch(`${BASE}${path}`, { ...options, headers });
  if (!res.ok) {
    const body = await res.json().catch(() => ({ error: res.statusText }));
    throw new ApiError(res.status, body.error || 'Request failed');
  }
  if (res.status === 204) return undefined as unknown as T;
  return res.json();
}

export class ApiError extends Error {
  constructor(public status: number, message: string) {
    super(message);
  }
}

// --- Auth ---
export const auth = {
  register: (email: string, password: string) =>
    request<{ userId: string }>('/auth/register', { method: 'POST', body: JSON.stringify({ email, password }) }),

  login: (email: string, password: string) =>
    request<{ token: string }>('/auth/login', { method: 'POST', body: JSON.stringify({ email, password }) }),

  logout: () => request<void>('/auth/logout', { method: 'POST' }),
};

// --- Photos ---
export const photos = {
  list: () => request<Photo[]>('/photos'),

  get: (id: string) => request<Photo>(`/photos/${id}`),

  upload: (file: File) => {
    const form = new FormData();
    form.append('file', file);
    return request<{ photoId: string }>('/photos/upload', { method: 'POST', body: form });
  },

  delete: (id: string) => request<void>(`/photos/${id}`, { method: 'DELETE' }),

  // <img> tags can't send Authorization headers, so the token is passed as a query
  // param for this endpoint only (backend explicitly allow-lists this for /thumbnail).
  thumbnail: (id: string) =>
    `${BASE}/photos/${id}/thumbnail${authToken ? `?access_token=${encodeURIComponent(authToken)}` : ''}`,

  // Full-resolution original for the canvas editor preview — same auth approach.
  original: (id: string) =>
    `${BASE}/photos/${id}/original${authToken ? `?access_token=${encodeURIComponent(authToken)}` : ''}`,
};

// --- Edit ---
export const edit = {
  getState: (photoId: string) =>
    request<EditState>(`/photos/${photoId}/edit/state`),

  crop: (photoId: string, crop: CropRegion) =>
    request<EditState>(`/photos/${photoId}/edit/crop`, { method: 'POST', body: JSON.stringify(crop) }),

  rotate: (photoId: string, angleDegrees: number) =>
    request<EditState>(`/photos/${photoId}/edit/rotate`, { method: 'POST', body: JSON.stringify({ angleDegrees }) }),

  flip: (photoId: string, flipHorizontal?: boolean, flipVertical?: boolean) =>
    request<EditState>(`/photos/${photoId}/edit/flip`, { method: 'POST', body: JSON.stringify({ flipHorizontal, flipVertical }) }),

  adjust: (photoId: string, type: AdjustmentType, value: number) =>
    request<EditState>(`/photos/${photoId}/edit/adjust`, { method: 'POST', body: JSON.stringify({ type, value }) }),

  resetAdjustment: (photoId: string, type: AdjustmentType) =>
    request<EditState>(`/photos/${photoId}/edit/adjust/reset`, { method: 'POST', body: JSON.stringify({ type }) }),

  resetAll: (photoId: string) =>
    request<EditState>(`/photos/${photoId}/edit/adjust/reset-all`, { method: 'POST' }),

  undo: (photoId: string) =>
    request<EditState>(`/photos/${photoId}/edit/undo`, { method: 'POST' }),

  redo: (photoId: string) =>
    request<EditState>(`/photos/${photoId}/edit/redo`, { method: 'POST' }),

  revert: (photoId: string) =>
    request<EditState>(`/photos/${photoId}/edit/revert`, { method: 'POST' }),

  applyPreset: (photoId: string, presetId: string) =>
    request<EditState>(`/photos/${photoId}/edit/apply-preset`, { method: 'POST', body: JSON.stringify({ presetId }) }),

  setPresetIntensity: (photoId: string, intensity: number) =>
    request<EditState>(`/photos/${photoId}/edit/preset-intensity`, { method: 'POST', body: JSON.stringify({ intensity }) }),
};

// --- Presets ---
export const presets = {
  list: () => request<Preset[]>('/presets'),

  save: (photoId: string, name: string) =>
    request<{ presetId: string }>(`/photos/${photoId}/presets/save`, { method: 'POST', body: JSON.stringify({ name }) }),

  rename: (presetId: string, newName: string) =>
    request<void>(`/presets/${presetId}/rename`, { method: 'PUT', body: JSON.stringify({ newName }) }),

  delete: (presetId: string) =>
    request<void>(`/presets/${presetId}`, { method: 'DELETE' }),

  import: (file: File) => {
    const form = new FormData();
    form.append('file', file);
    return request<{ presetId: string }>('/presets/import', { method: 'POST', body: form });
  },

  exportUrl: (presetId: string) => `${BASE}/presets/${presetId}/export`,
};

// --- Export ---
export const exportPhoto = {
  download: async (photoId: string, format: string, quality: number): Promise<Blob> => {
    const headers: Record<string, string> = { 'Content-Type': 'application/json' };
    if (authToken) headers['Authorization'] = `Bearer ${authToken}`;
    const res = await fetch(`${BASE}/photos/${photoId}/export`, {
      method: 'POST',
      headers,
      body: JSON.stringify({ format, quality }),
    });
    if (!res.ok) throw new ApiError(res.status, 'Export failed');
    return res.blob();
  },
};
