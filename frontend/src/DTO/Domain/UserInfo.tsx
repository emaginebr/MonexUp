/**
 * UserInfo — account data returned by the MonexUp API
 * (`/Auth/login`, `/Auth/register`, `/Auth/me`, `/User/update`,
 * `/User/getBySlug/{slug}`). See the auth API contract of spec 013.
 *
 * The public variant (`getBySlug`) only fills `userId`, `name`, `slug` and
 * `imageUrl`. `imageUrl` is always null for now (no profile photo).
 *
 * `password` is a client-only field used by the legacy signup wizards that
 * keep the form state inside `UserContext.user`; it is never returned by the API.
 */
export default interface UserInfo {
  userId: number;
  name: string;
  slug: string;
  email?: string;
  phone?: string;
  idDocument?: string;
  isAdmin?: boolean;
  imageUrl?: string | null;
  password?: string;
}
