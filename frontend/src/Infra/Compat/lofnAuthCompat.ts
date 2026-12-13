import { useEffect, useState } from "react";
import { AUTH_CHANGED_EVENT, AUTH_STORAGE_KEY, getStoredToken } from "../../Business/Impl/AuthBusiness";

/**
 * Compatibility module for `lofn-react`.
 *
 * `lofn-react@0.2.x` still imports `useAuth` from the legacy auth package
 * (peer dependency) and uses ONLY `useAuth().token` inside `LofnProvider`,
 * overriding `config.getToken`. That package was removed from the app, so
 * `vite.config.ts` aliases the import to this module, which exposes the
 * token of the MonexUp session (`mnx.auth`).
 *
 * Remove this file and the alias once `lofn-react` drops that dependency.
 */
export function useAuth(): { token: string | null } {
  const [token, setToken] = useState<string | null>(() => getStoredToken());

  useEffect(() => {
    const refresh = () => setToken(getStoredToken());
    const onStorage = (e: StorageEvent) => {
      if (e.key === null || e.key === AUTH_STORAGE_KEY) refresh();
    };
    window.addEventListener(AUTH_CHANGED_EVENT, refresh);
    window.addEventListener("storage", onStorage);
    return () => {
      window.removeEventListener(AUTH_CHANGED_EVENT, refresh);
      window.removeEventListener("storage", onStorage);
    };
  }, []);

  return { token };
}
