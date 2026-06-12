declare global {
  interface Window { MEDITRACK_API_BASE?: string; }
}

// Overridable at deploy time (GitHub Pages injects window.MEDITRACK_API_BASE in index.html).
export const API_BASE = window.MEDITRACK_API_BASE ?? 'http://localhost:5190';
export const API_URL = `${API_BASE}/api/v1`;
