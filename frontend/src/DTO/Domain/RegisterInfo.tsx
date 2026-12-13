/** Request body of `POST /Auth/register`. */
export default interface RegisterInfo {
  name: string;
  email: string;
  phone: string;
  idDocument: string;
  password: string;
}
