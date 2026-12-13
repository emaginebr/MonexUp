import AuthSession from "../Domain/AuthSession";
import { LanguageEnum } from "../Enum/LanguageEnum";
import ProviderResult from "./ProviderResult";

interface IAuthProvider {
    loading: boolean;
    /** Current session (from `mnx.auth`), or null when logged out / expired. */
    sessionInfo: AuthSession;
    language: LanguageEnum;
    setLanguage: (value: LanguageEnum) => void;
    loginWithEmail: (email: string, password: string) => Promise<ProviderResult>;
    logout: () => ProviderResult;
    loadUserSession: () => Promise<ProviderResult>;
}

export default IAuthProvider;
