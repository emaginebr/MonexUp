import IHttpClient, { HttpClientOptions } from "../Interface/IHttpClient";
import axios, { AxiosInstance, AxiosRequestConfig } from 'axios';
import ApiResponse from "../../DTO/Services/ApiResponse";
import AuthFactory from "../../Business/Factory/AuthFactory";
import { getStoredToken } from "../../Business/Impl/AuthBusiness";
// Same singleton configured in src/i18n.tsx (no init side effects here).
import i18n from "i18next";

/** Route the user is sent to after a 401 on an authenticated call. */
export const LOGIN_ROUTE = "/login";

const isDev = process.env.REACT_APP_PRODUCTION === "0";

function extractMessage(data: any): string {
  if (data === null || data === undefined) return "";
  if (typeof data === "string") return data;
  return (
    data.mensagem ||
    data.mensagemErro ||
    data.message ||
    data.title ||
    JSON.stringify(data)
  );
}

/** Clears the session and sends the user to the login page (keeps the return URL). */
function forceLogin(logoff?: () => void): void {
  AuthFactory.AuthBusiness.cleanSession();
  if (logoff) {
    logoff();
  }
  const { pathname, search } = window.location;
  if (pathname === LOGIN_ROUTE || pathname.endsWith("/account/login")) return;
  const returnUrl = encodeURIComponent(pathname + search);
  window.location.href = `${LOGIN_ROUTE}?returnUrl=${returnUrl}`;
}

const HttpClient = (): IHttpClient => {
  let axiosInstance: AxiosInstance;
  let logoff: (() => void) | undefined;
  let logoutOn401 = true;

  const toError = <T,>(error: any, path: string, requiresAuth: boolean): ApiResponse<T> => {
    if (error?.response) {
      const status: number = error.response.status;
      console.error(
        "Erro na solicitação do endpoint: " + path +
        "\nHttp Status: " + status +
        "\nDescrição: " + JSON.stringify(error.response.data)
      );
      if (requiresAuth && logoutOn401 && status === 401) {
        forceLogin(logoff);
      }
      // 503 = an integration (Lofn/ProxyPay) refused the user's token on the
      // backend side. Every screen that shows `mensagemErro` gets the
      // friendly, translated text instead of the raw API message.
      const messageError = status === 503
        ? i18n.t("integration_unavailable")
        : extractMessage(error.response.data);
      return {
        httpStatus: status.toString(),
        messageError,
        success: false,
        data: error.response.data,
      };
    }
    if (error?.request) {
      console.error("Sem resposta do endpoint: " + path);
      return {
        httpStatus: "",
        messageError: error.message || "Sem resposta do servidor",
        success: false,
        data: null,
      };
    }
    console.error("Erro desconhecido no endpoint: " + path + "\nDescrição: " + error?.message);
    return {
      httpStatus: "",
      messageError: error?.message || "Erro desconhecido",
      success: false,
      data: null,
    };
  };

  const authHeaders = (bearerToken?: string): Record<string, string> => {
    const token = bearerToken || getStoredToken();
    const headers: Record<string, string> = { "Content-Type": "application/json" };
    if (token) {
      headers["Authorization"] = "Bearer " + token;
    }
    return headers;
  };

  const run = async <T,>(
    method: "get" | "post" | "put" | "delete",
    path: string,
    body: any,
    requiresAuth: boolean,
    config?: AxiosRequestConfig
  ): Promise<ApiResponse<T>> => {
    if (isDev) {
      console.info("Requisição: " + method.toUpperCase() + " " + path);
    }
    try {
      const response =
        method === "get" || method === "delete"
          ? await axiosInstance[method](path, config)
          : await axiosInstance[method](path, body, config);
      return {
        data: response.data,
        httpStatus: response.status.toString(),
        success: true,
        messageError: "",
      };
    } catch (error) {
      return toError<T>(error, path, requiresAuth);
    }
  };

  return {
    init: (baseUrl: string, defaultHeaders?: Record<string, string>, options?: HttpClientOptions) => {
      axiosInstance = axios.create({
        baseURL: baseUrl,
        headers: defaultHeaders,
      });
      logoutOn401 = options?.logoutOn401 ?? true;
    },
    setLogoff: (logoffCallback: () => void) => {
      logoff = logoffCallback;
    },
    doPost: <T,>(path: string, parameters: any) =>
      run<T>("post", path, parameters, false),
    doPostAuth: <T,>(path: string, parameters: any, bearerToken?: string) =>
      run<T>("post", path, parameters, true, { headers: authHeaders(bearerToken) }),
    doPutAuth: <T,>(path: string, parameters: any, bearerToken?: string) =>
      run<T>("put", path, parameters, true, { headers: authHeaders(bearerToken) }),
    doGetAuth: <T,>(path: string, bearerToken?: string) =>
      run<T>("get", path, null, true, { headers: authHeaders(bearerToken) }),
    doDeleteAuth: <T,>(path: string, bearerToken?: string) =>
      run<T>("delete", path, null, true, { headers: authHeaders(bearerToken) }),
    doGet: <T,>(path: string, parameters: any) =>
      run<T>("get", path, null, false, parameters ? { params: parameters } : undefined),
    doPostFormData: <T,>(path: string, parameters: FormData) =>
      run<T>("post", path, parameters, false, {
        headers: { "Content-Type": "multipart/form-data" },
      }),
    doPostFormDataAuth: <T,>(path: string, parameters: FormData, bearerToken?: string) => {
      const headers = authHeaders(bearerToken);
      headers["Content-Type"] = "multipart/form-data";
      return run<T>("post", path, parameters, true, { headers });
    },
  };
};

export { HttpClient };
