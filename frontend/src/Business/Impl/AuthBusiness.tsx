import AuthResult from "../../DTO/Domain/AuthResult";
import AuthSession from "../../DTO/Domain/AuthSession";
import UserInfo from "../../DTO/Domain/UserInfo";
import { LanguageEnum } from "../../DTO/Enum/LanguageEnum";
import IAuthBusiness from "../Interfaces/IAuthBusiness";

/** localStorage key holding `{ token, expiresAt, user }`. */
export const AUTH_STORAGE_KEY = "mnx.auth";

/** Event fired on `window` whenever the stored session changes. */
export const AUTH_CHANGED_EVENT = "mnx-auth-changed";

function isExpired(expiresAt: string): boolean {
  if (!expiresAt) return true;
  const ts = Date.parse(expiresAt);
  return Number.isNaN(ts) || ts <= Date.now();
}

function notifyChange(): void {
  window.dispatchEvent(new Event(AUTH_CHANGED_EVENT));
}

/**
 * Reads the stored session. Invalid JSON or an expired `expiresAt`
 * discards the entry and returns null.
 */
export function readStoredAuth(): AuthResult | null {
  let raw: string | null;
  try {
    raw = window.localStorage.getItem(AUTH_STORAGE_KEY);
  } catch (err) {
    console.warn("localStorage indisponível ao ler a sessão:", err);
    return null;
  }
  if (!raw) return null;
  let parsed: AuthResult | null = null;
  try {
    parsed = JSON.parse(raw) as AuthResult;
  } catch (err) {
    console.warn("Sessão armazenada inválida; descartando.", err);
  }
  if (!parsed || !parsed.token || !parsed.user || isExpired(parsed.expiresAt)) {
    window.localStorage.removeItem(AUTH_STORAGE_KEY);
    return null;
  }
  return parsed;
}

/** Token of the current (non-expired) session, or null. */
export function getStoredToken(): string | null {
  return readStoredAuth()?.token ?? null;
}

function toSession(auth: AuthResult): AuthSession {
  return {
    userId: auth.user.userId,
    email: auth.user.email || "",
    name: auth.user.name || "",
    slug: auth.user.slug || "",
    token: auth.token,
    expiresAt: auth.expiresAt,
    isAdmin: auth.user.isAdmin === true,
    language: LanguageEnum.Portuguese,
  };
}

const AuthBusiness: IAuthBusiness = {
  getSession: () => {
    const auth = readStoredAuth();
    return auth ? toSession(auth) : null;
  },
  setSession: (auth: AuthResult) => {
    window.localStorage.setItem(
      AUTH_STORAGE_KEY,
      JSON.stringify({ token: auth.token, expiresAt: auth.expiresAt, user: auth.user })
    );
    notifyChange();
  },
  updateUser: (user: UserInfo) => {
    const auth = readStoredAuth();
    if (!auth) return;
    window.localStorage.setItem(
      AUTH_STORAGE_KEY,
      JSON.stringify({ token: auth.token, expiresAt: auth.expiresAt, user })
    );
    notifyChange();
  },
  cleanSession: () => {
    window.localStorage.removeItem(AUTH_STORAGE_KEY);
    notifyChange();
  },
};

export default AuthBusiness;
