import { getIdToken } from "./auth.service.js";
import { ApiError } from "./apiError.js";

const API_URL = import.meta.env.VITE_API_BASE_URL?.trim().replace(/\/+$/, "");

let forbiddenHandler = null;

/**
 * Connects forbidden API responses to the application's navigation handler.
 * @param {(() => (Promise<void> | void)) | null} handler Handler, or null to disconnect it.
 */
export function setForbiddenHandler(handler) {
  forbiddenHandler = handler;
}

async function readServerMessage(response) {
  try {
    const body = await response.json();
    if (typeof body?.message === "string") return body.message;
    if (typeof body?.Message === "string") return body.Message;
    const validation = body?.errors && Object.values(body.errors).flat()[0];
    if (typeof validation === "string") return validation;
    if (typeof body?.title === "string") return body.title;
  } catch {
    // Ignore parsing errors and fall back to the default error handling.
  }
  return null;
}

/**
 * Sends an API request with shared authentication and error handling.
 * @param {string} path The path relative to the configured API URL.
 * @param {RequestInit & {authenticated?: boolean, redirectOnForbidden?: boolean}} [options] Request and navigation options.
 * @returns {Promise<Response>} The successful response.
 * @throws {ApiError} If authentication is missing or the server rejects the request.
 * @throws {Error} If configuration or network access fails.
 */
export async function apiRequest(path, options = {}) {
  if (!API_URL) {
    throw new Error("Missing VITE_API_BASE_URL. Set it in .env.local before calling the API.");
  }

  if (typeof path !== "string" || path.trim() === "") {
    throw new TypeError("API request path must be a non-empty string.");
  }

  const { authenticated = true, redirectOnForbidden = true, ...fetchOptions } = options;
  const headers = new Headers(fetchOptions.headers);

  if (authenticated) {
    try {
      const token = await getIdToken();
      headers.set("Authorization", `Bearer ${token}`);
    } catch {
      throw new ApiError("User authentication is required.", 401);
    }
  }

  const normalizedPath = path.replace(/^\/+/, "");
  const response = await fetch(`${API_URL}/${normalizedPath}`, {
    ...fetchOptions,
    headers,
  });

  if (!response.ok) {
    const message = await readServerMessage(response);
    if (response.status === 401) {
      throw new ApiError(message ?? "Invalid or expired session. Please sign in again.", 401);
    }
    if (response.status === 403) {
      if (redirectOnForbidden) await forbiddenHandler?.();
      throw new ApiError(message ?? "You do not have permission to access this resource.", 403);
    }

    throw new ApiError(message ?? `Server error: ${response.status}`, response.status);
  }

  return response;
}
