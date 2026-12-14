import { HttpClient } from "../Infra/Impl/HttpClient";
import IHttpClient from "../Infra/Interface/IHttpClient";
import ApiResponse from "../DTO/Services/ApiResponse";
import { ServiceResult } from "../types/payment";

export const API_BASE_URL: string = (import.meta.env.VITE_API_URL || "").replace(/\/+$/, "");
const TENANT_HEADERS = { "X-Tenant-Id": import.meta.env.VITE_TENANT_ID || "monexup" };

/** Creates a client bound to the MonexUp API (never any other host). */
export function createApiClient(): IHttpClient {
  const client = HttpClient();
  client.init(API_BASE_URL, TENANT_HEADERS);
  return client;
}

/** Normalizes the shared HttpClient envelope into a ServiceResult carrying the API `code`. */
export function toResult<T>(resp: ApiResponse<T>): ServiceResult<T> {
  const httpStatus = parseInt(resp.httpStatus || "0", 10) || (resp.success ? 200 : 0);
  if (resp.success) {
    return { ok: true, httpStatus, data: resp.data };
  }
  const body = resp.data as unknown as { code?: string; message?: string } | null;
  return {
    ok: false,
    httpStatus,
    code: body && typeof body === "object" ? body.code : undefined,
    message: resp.messageError,
  };
}
