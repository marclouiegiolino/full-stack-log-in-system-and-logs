/**
 * Central API client with automatic silent token refresh.
 *
 * On any protected request that returns 401 { code: "TOKEN_EXPIRED" }:
 *   1. Calls POST /api/auth/refresh (refresh_token cookie is sent automatically)
 *   2. If refresh succeeds  → stores new token + retries original request
 *   3. If refresh fails     → clears session + redirects to /login (auto-logout)
 */

const BASE_URL = "http://localhost:5102";

let isRefreshing = false;
// Queue of resolve/reject pairs waiting on the in-flight refresh
let refreshQueue: Array<{ resolve: (token: string) => void; reject: (err: any) => void }> = [];

function processQueue(token: string | null, error: any = null) {
  refreshQueue.forEach(({ resolve, reject }) => {
    if (token) resolve(token);
    else reject(error);
  });
  refreshQueue = [];
}

async function refreshAccessToken(): Promise<string> {
  const currentToken = localStorage.getItem("token") ?? "";

  const res = await fetch(`${BASE_URL}/api/auth/refresh`, {
    method: "POST",
    credentials: "include",                          // send refresh_token cookie
    headers: {
      "Content-Type": "application/json",
      ...(currentToken ? { Authorization: `Bearer ${currentToken}` } : {}),
    },
  });

  if (!res.ok) {
    throw new Error("refresh_failed");
  }

  const data = await res.json();
  const newToken: string = data.token;

  localStorage.setItem("token", newToken);

  // Update stored user data with any fresh fields returned
  const existing = JSON.parse(localStorage.getItem("user") ?? "{}");
  localStorage.setItem("user", JSON.stringify({ ...existing, ...data }));

  return newToken;
}

function autoLogout() {
  localStorage.removeItem("token");
  localStorage.removeItem("user");
  window.location.href = "/login";
}

export async function apiFetch(
  path: string,
  options: RequestInit = {},
  _retry = true
): Promise<Response> {
  const token = localStorage.getItem("token");

  const headers: Record<string, string> = {
    "Content-Type": "application/json",
    ...(options.headers as Record<string, string>),
    ...(token ? { Authorization: `Bearer ${token}` } : {}),
  };

  const res = await fetch(`${BASE_URL}${path}`, {
    ...options,
    headers,
    credentials: "include",   // always send cookies (refresh_token, device_id)
  });

  // Happy path
  if (res.status !== 401) return res;

  // Parse the 401 body to check for TOKEN_EXPIRED
  let body: any = {};
  try {
    body = await res.clone().json();
  } catch {}

  if (body?.code !== "TOKEN_EXPIRED" || !_retry) {
    // Hard 401 (wrong credentials, missing token, forbidden) — logout
    autoLogout();
    return res;
  }

  // ── TOKEN_EXPIRED ─────────────────────────────────────────────────
  if (isRefreshing) {
    // Another request already triggered a refresh — queue and wait
    return new Promise((resolve, reject) => {
      refreshQueue.push({
        resolve: (newToken) => {
          const retryHeaders = { ...headers, Authorization: `Bearer ${newToken}` };
          resolve(fetch(`${BASE_URL}${path}`, { ...options, headers: retryHeaders, credentials: "include" }));
        },
        reject,
      });
    });
  }

  isRefreshing = true;

  try {
    const newToken = await refreshAccessToken();
    processQueue(newToken);
    isRefreshing = false;

    // Retry the original request once with the new token
    return apiFetch(path, options, false);
  } catch (err) {
    processQueue(null, err);
    isRefreshing = false;
    autoLogout();
    return res;
  }
}

/**
 * Proactive silent refresh — call this on a timer before the token expires.
 * Returns true if the token was refreshed, false if it failed (and auto-logout ran).
 */
export async function proactiveRefresh(): Promise<boolean> {
  try {
    await refreshAccessToken();
    return true;
  } catch {
    autoLogout();
    return false;
  }
}

/**
 * Returns how many seconds until the stored JWT expires.
 * Decodes the exp claim client-side without verification.
 */
export function getTokenSecondsRemaining(): number {
  const token = localStorage.getItem("token");
  if (!token) return 0;
  try {
    const [, payload] = token.split(".");
    const { exp } = JSON.parse(atob(payload));
    return Math.max(0, exp - Math.floor(Date.now() / 1000));
  } catch {
    return 0;
  }
}
