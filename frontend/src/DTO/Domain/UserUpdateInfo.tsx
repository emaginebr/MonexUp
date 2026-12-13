/** Request body of `PUT /User/update` (always the account of the token). */
export default interface UserUpdateInfo {
  name: string;
  slug: string;
  phone: string;
  idDocument: string;
}
