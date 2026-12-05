const API_BASE = import.meta.env.VITE_API_BASE_URL || 'https://ticketengine.onrender.com';
const DEFAULT_TIMEOUT_MS = 15000;

export class ApiError extends Error {
  constructor(message, status, data = null) {
    super(message);
    this.name = 'ApiError';
    this.status = status;
    this.data = data;
  }
}

export async function httpRequest(
  path,
  { method = 'GET', body, headers = {}, token, timeoutMs = DEFAULT_TIMEOUT_MS, skipAuthRedirect = false } = {}
) {
  const controller = new AbortController();
  const timeoutId = setTimeout(() => controller.abort(), timeoutMs);

  const authToken = token ?? localStorage.getItem('te_token');
  const requestHeaders = {
    'Content-Type': 'application/json',
    ...headers,
  };

  if (authToken) {
    requestHeaders['Authorization'] = `Bearer ${authToken}`;
  }

  try {
    const response = await fetch(`${API_BASE}${path}`, {
      method,
      headers: requestHeaders,
      body: body ? JSON.stringify(body) : undefined,
      signal: controller.signal,
    });

    const rawText = await response.text();
    let data = null;
    try {
      data = rawText ? JSON.parse(rawText) : null;
    } catch {
      data = { raw: rawText };
    }

    if (!response.ok) {
      if (response.status === 401 && !skipAuthRedirect) {
        window.dispatchEvent(new Event('te:unauthorized'));
      }
      const message = data?.error || data?.title || `HTTP ${response.status} Error`;
      throw new ApiError(message, response.status, data);
    }

    return {
      status: response.status,
      idempotentReplay: response.headers.get('X-Idempotent-Replay') === 'true',
      data,
    };
  } catch (err) {
    if (err.name === 'AbortError') {
      throw new ApiError('Request timed out. The Render server may be waking up—please retry.', 408);
    }
    throw err;
  } finally {
    clearTimeout(timeoutId);
  }
}
