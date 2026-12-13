import UserInfo from "./UserInfo";

/** Response of `POST /Auth/login` and `POST /Auth/register`. */
export default interface AuthResult {
  token: string;
  expiresAt: string;
  user: UserInfo;
}
