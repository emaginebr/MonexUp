import { LanguageEnum } from "../Enum/LanguageEnum";

/**
 * AuthSession — in-memory view of the logged-in user, derived from the
 * `mnx.auth` localStorage entry (`{ token, expiresAt, user }`).
 */
export default interface AuthSession {
  userId: number;
  email: string;
  name: string;
  slug: string;
  token: string;
  expiresAt: string;
  isAdmin: boolean;
  language: LanguageEnum;
}
