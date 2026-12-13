import { useCallback, useEffect, useState } from 'react';
import ProviderResult from '../../DTO/Contexts/ProviderResult';
import IAuthProvider from '../../DTO/Contexts/IAuthProvider';
import AuthContext from './AuthContext';
import AuthSession from '../../DTO/Domain/AuthSession';
import { LanguageEnum } from '../../DTO/Enum/LanguageEnum';
import AuthFactory from '../../Business/Factory/AuthFactory';
import UserFactory from '../../Business/Factory/UserFactory';
import { AUTH_CHANGED_EVENT, AUTH_STORAGE_KEY } from '../../Business/Impl/AuthBusiness';

/**
 * AuthProvider — session state backed by the `mnx.auth` localStorage entry.
 * An expired session is discarded on load (AuthBusiness.getSession). The
 * session is re-read whenever it changes in this tab (custom event) or in
 * another tab (`storage` event), e.g. after HttpClient clears it on a 401.
 */
export default function AuthProvider(props: any) {
  const [loading, setLoading] = useState<boolean>(false);
  const [language, setLanguage] = useState<LanguageEnum>(LanguageEnum.Portuguese);
  const [session, setSession] = useState<AuthSession>(() => AuthFactory.AuthBusiness.getSession());

  useEffect(() => {
    const refresh = () => setSession(AuthFactory.AuthBusiness.getSession());
    const onStorage = (e: StorageEvent) => {
      if (e.key === null || e.key === AUTH_STORAGE_KEY) refresh();
    };
    window.addEventListener(AUTH_CHANGED_EVENT, refresh);
    window.addEventListener('storage', onStorage);
    return () => {
      window.removeEventListener(AUTH_CHANGED_EVENT, refresh);
      window.removeEventListener('storage', onStorage);
    };
  }, []);

  const loginWithEmail = useCallback(async (email: string, password: string): Promise<ProviderResult> => {
    setLoading(true);
    try {
      const ret = await UserFactory.UserBusiness.login(email, password);
      setSession(AuthFactory.AuthBusiness.getSession());
      return {
        sucesso: ret.sucesso,
        mensagemErro: ret.sucesso ? "" : ret.mensagem,
        mensagemSucesso: ret.sucesso ? "User Logged" : "",
        httpStatus: ret.httpStatus,
      };
    } finally {
      setLoading(false);
    }
  }, []);

  const logout = useCallback((): ProviderResult => {
    AuthFactory.AuthBusiness.cleanSession();
    setSession(null);
    return { sucesso: true, mensagemErro: "", mensagemSucesso: "User logged out" };
  }, []);

  const loadUserSession = useCallback(async (): Promise<ProviderResult> => {
    const current = AuthFactory.AuthBusiness.getSession();
    setSession(current);
    return current
      ? { sucesso: true, mensagemErro: "", mensagemSucesso: "Session loaded" }
      : { sucesso: false, mensagemErro: "Session not loaded", mensagemSucesso: "" };
  }, []);

  const authProviderValue: IAuthProvider = {
    loading,
    sessionInfo: session,
    language,
    setLanguage,
    loginWithEmail,
    logout,
    loadUserSession,
  };

  return (
    <AuthContext.Provider value={authProviderValue}>
      {props.children}
    </AuthContext.Provider>
  );
}
