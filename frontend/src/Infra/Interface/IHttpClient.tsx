import ApiResponse from "../../DTO/Services/ApiResponse";

export interface HttpClientOptions {
  /**
   * When true (default), a 401 on an authenticated call clears the `mnx.auth`
   * session and redirects to `/login`. Disable for clients that talk to
   * external APIs (Lofn, ProxyPay, Dedalo) whose 401 does not mean the
   * MonexUp session is invalid.
   */
  logoutOn401?: boolean;
}

/**
 * HTTP client used by every service. `*Auth` methods send
 * `Authorization: Bearer {token}`; when `bearerToken` is omitted the token of
 * the current `mnx.auth` session is used.
 */
interface IHttpClient {
  init: (baseUrl: string, defaultHeaders?: Record<string, string>, options?: HttpClientOptions) => void;
  setLogoff: (logoffCallback: () => void) => void;
  doPost: <T>(path: string, parameters: any) => Promise<ApiResponse<T>>;
  doPostAuth: <T>(path: string, parameters: any, bearerToken?: string) => Promise<ApiResponse<T>>;
  doPutAuth: <T>(path: string, parameters: any, bearerToken?: string) => Promise<ApiResponse<T>>;
  doGetAuth: <T>(path: string, bearerToken?: string) => Promise<ApiResponse<T>>;
  doDeleteAuth: <T>(path: string, bearerToken?: string) => Promise<ApiResponse<T>>;
  doGet: <T>(path: string, parameters: any) => Promise<ApiResponse<T>>;
  doPostFormData: <T>(path: string, parameters: FormData) => Promise<ApiResponse<T>>;
  doPostFormDataAuth: <T>(path: string, parameters: FormData, bearerToken?: string) => Promise<ApiResponse<T>>;
}

export default IHttpClient;
