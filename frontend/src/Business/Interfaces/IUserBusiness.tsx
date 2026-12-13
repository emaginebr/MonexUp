import BusinessResult from "../../DTO/Business/BusinessResult";
import AuthResult from "../../DTO/Domain/AuthResult";
import RegisterInfo from "../../DTO/Domain/RegisterInfo";
import UserInfo from "../../DTO/Domain/UserInfo";
import UserUpdateInfo from "../../DTO/Domain/UserUpdateInfo";
import IUserService from "../../Services/Interfaces/IUserService";

export default interface IUserBusiness {
  init: (userService: IUserService) => void;
  /** Creates the account and stores the returned session (`mnx.auth`). */
  register: (info: RegisterInfo) => Promise<BusinessResult<AuthResult>>;
  /** Logs in and stores the returned session (`mnx.auth`). */
  login: (email: string, password: string) => Promise<BusinessResult<AuthResult>>;
  getMe: () => Promise<BusinessResult<UserInfo>>;
  update: (info: UserUpdateInfo) => Promise<BusinessResult<UserInfo>>;
  changePassword: (currentPassword: string, newPassword: string) => Promise<BusinessResult<boolean>>;
  getBySlug: (slug: string) => Promise<BusinessResult<UserInfo>>;
}
