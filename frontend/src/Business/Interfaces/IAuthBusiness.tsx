import AuthResult from "../../DTO/Domain/AuthResult";
import AuthSession from "../../DTO/Domain/AuthSession";
import UserInfo from "../../DTO/Domain/UserInfo";

export default interface IAuthBusiness {
  /** Current session, or null when absent/expired (an expired entry is discarded). */
  getSession: () => AuthSession | null;
  /** Persists `{ token, expiresAt, user }` under the `mnx.auth` key. */
  setSession: (auth: AuthResult) => void;
  /** Refreshes the user snapshot kept with the current token. */
  updateUser: (user: UserInfo) => void;
  cleanSession: () => void;
}
