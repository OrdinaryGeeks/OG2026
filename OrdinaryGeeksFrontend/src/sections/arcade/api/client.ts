import type { ProblemBody } from '@arcade/types/api';

/**
 * Thrown on every non-2xx response from the API. Carries the structured
 * ProblemBody when the server returned one, plus the raw status.
 */
export class ApiError extends Error {
  public readonly status: number;
  public readonly code: ProblemBody['error']['code'] | 'network' | 'unknown';
  public readonly details?: Array<{ path: string; message: string }>;

  constructor(args: {
    status: number;
    code: ApiError['code'];
    message: string;
    details?: Array<{ path: string; message: string }>;
  }) {
    super(args.message);
    this.status = args.status;
    this.code = args.code;
    this.details = args.details;
  }

  /** True if this looks like a stale-version conflict from a PUT. */
  get isVersionConflict(): boolean {
    return this.status === 409 && this.code === 'conflict';
  }
}

let bearerTokenSupplier: () => string | null = () => null;

/**
 * Wires a token supplier (called on every request). The auth store registers
 * itself here so we don't have to thread the token through call sites.
 */
export function setBearerTokenSupplier(supplier: () => string | null) {
  bearerTokenSupplier = supplier;
}

let onUnauthorized: () => void = () => {};
export function setUnauthorizedHandler(fn: () => void) {
  onUnauthorized = fn;
}

interface RequestOptions {
  method?: 'GET' | 'POST' | 'PUT' | 'DELETE' | 'PATCH';
  body?: unknown;
  /** Some endpoints want raw text passthrough (envelope JSON) — set true to skip stringify. */
  rawBody?: boolean;
  /** Skip parsing the response — return the Response object. */
  raw?: boolean;
  signal?: AbortSignal;
  headers?: Record<string, string>;
}

export async function apiFetch<T>(path: string, opts: RequestOptions = {}): Promise<T> {
  const { method = 'GET', body, rawBody = false, raw = false, signal, headers = {} } = opts;

  const finalHeaders: Record<string, string> = {
    Accept: 'application/json',
    ...headers,
  };

  const token = bearerTokenSupplier();
  if (token) finalHeaders.Authorization = `Bearer ${token}`;

  let payload: BodyInit | undefined;
  if (body !== undefined) {
    if (rawBody) {
      payload = body as BodyInit;
      if (!finalHeaders['Content-Type']) finalHeaders['Content-Type'] = 'application/json';
    } else {
      payload = JSON.stringify(body);
      finalHeaders['Content-Type'] = 'application/json';
    }
  }

  let res: Response;
  try {
    res = await fetch(path, {
      method,
      headers: finalHeaders,
      body: payload,
      credentials: 'include',
      signal,
    });
  } catch (err) {
    throw new ApiError({
      status: 0,
      code: 'network',
      message: err instanceof Error ? err.message : 'Network error',
    });
  }

  if (res.status === 401) onUnauthorized();

  if (raw) return res as unknown as T;

  if (res.status === 204) return undefined as unknown as T;

  // Try to parse JSON regardless of status — backend returns ProblemBody on errors.
  const text = await res.text();
  let json: unknown = undefined;
  if (text) {
    try { json = JSON.parse(text); }
    catch {
      // Non-JSON response.
      if (!res.ok) {
        throw new ApiError({ status: res.status, code: 'unknown', message: text || res.statusText });
      }
      // Successful but non-JSON — return the raw text (rare).
      return text as unknown as T;
    }
  }

  if (!res.ok) {
    const problem = json as ProblemBody | undefined;
    if (problem?.error) {
      throw new ApiError({
        status: res.status,
        code: problem.error.code,
        message: problem.error.message,
        details: problem.error.details,
      });
    }
    throw new ApiError({ status: res.status, code: 'unknown', message: res.statusText });
  }

  return json as T;
}
