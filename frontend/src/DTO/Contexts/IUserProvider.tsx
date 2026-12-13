import RegisterInfo from "../Domain/RegisterInfo";
import UserInfo from "../Domain/UserInfo";
import UserUpdateInfo from "../Domain/UserUpdateInfo";
import ProviderResult from "./ProviderResult";
import UserProviderResult from "./UserProviderResult";

interface IUserProvider {
    loading: boolean;
    loadingUpdate: boolean;
    loadingPassword: boolean;

    /** Account being viewed/edited (also used as form state by signup wizards). */
    user: UserInfo;
    setUser: (user: UserInfo) => void;

    getMe: () => Promise<UserProviderResult>;
    getBySlug: (slug: string) => Promise<UserProviderResult>;
    /** Creates the account (`POST /Auth/register`); the returned session is stored, so the user is logged in. */
    insert: (info: RegisterInfo) => Promise<UserProviderResult>;
    update: (info: UserUpdateInfo) => Promise<UserProviderResult>;
    /** Logs in (`POST /Auth/login`) and stores the session. */
    loginWithEmail: (email: string, password: string) => Promise<UserProviderResult>;
    changePassword: (currentPassword: string, newPassword: string) => Promise<ProviderResult>;
}

export default IUserProvider;
