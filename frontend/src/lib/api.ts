const API_BASE = process.env.NEXT_PUBLIC_API_URL ?? "http://localhost:5180/api";

export class ApiError extends Error {
  status: number;
  constructor(status: number, message: string) {
    super(message);
    this.status = status;
  }
}

export function getStoredToken(): string | null {
  if (typeof window === "undefined") return null;
  return localStorage.getItem("coreacc_token");
}

export function setStoredToken(token: string | null) {
  if (typeof window === "undefined") return;
  if (token) localStorage.setItem("coreacc_token", token);
  else localStorage.removeItem("coreacc_token");
}

function handleMidSessionUnauthorized(path: string) {
  if (typeof window === "undefined") return;
  if (path.startsWith("/auth/login") || path.startsWith("/auth/logout")) return;
  setStoredToken(null);
  window.dispatchEvent(new CustomEvent("coreacc:unauthorized"));
  if (!window.location.pathname.startsWith("/login")) {
    window.location.replace("/login?expired=1");
  }
}

export async function apiFetch<T>(
  path: string,
  options: RequestInit & { companyId?: string | null } = {}
): Promise<T> {
  const token = getStoredToken();
  const headers = new Headers(options.headers);
  const isFormData = typeof FormData !== "undefined" && options.body instanceof FormData;
  if (!isFormData && !headers.has("Content-Type") && options.body) {
    headers.set("Content-Type", "application/json");
  }
  if (token) {
    headers.set("Authorization", `Bearer ${token}`);
  }
  if (options.companyId) {
    headers.set("X-Company-Id", options.companyId);
  }

  const res = await fetch(`${API_BASE}${path}`, {
    ...options,
    headers,
  });

  if (!res.ok) {
    if (res.status === 401) {
      handleMidSessionUnauthorized(path);
    }
    let msg = `HTTP ${res.status}`;
    try {
      const data = (await res.json()) as { message?: string };
      if (data?.message) msg = data.message;
    } catch {
      // ignore non-json error bodies
    }
    throw new ApiError(res.status, msg);
  }

  if (res.status === 204) {
    return undefined as T;
  }

  return (await res.json()) as T;
}

export async function apiFetchBlob(path: string, companyId?: string | null): Promise<Blob> {
  const token = getStoredToken();
  const headers = new Headers();
  if (token) headers.set("Authorization", `Bearer ${token}`);
  if (companyId) headers.set("X-Company-Id", companyId);

  const res = await fetch(`${API_BASE}${path}`, { headers });
  if (!res.ok) {
    if (res.status === 401) {
      handleMidSessionUnauthorized(path);
    }
    let msg = `HTTP ${res.status}`;
    try {
      const data = (await res.json()) as { message?: string };
      if (data?.message) msg = data.message;
    } catch {
      // ignore non-json error bodies
    }
    throw new ApiError(res.status, msg);
  }
  return await res.blob();
}

export async function apiDownloadFile(path: string, filename: string, companyId?: string | null) {
  const blob = await apiFetchBlob(path, companyId);
  const url = URL.createObjectURL(blob);
  const a = document.createElement("a");
  a.href = url;
  a.download = filename;
  a.click();
  URL.revokeObjectURL(url);
}
