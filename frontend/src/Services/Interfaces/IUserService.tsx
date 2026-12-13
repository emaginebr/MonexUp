import AuthResult from "../../DTO/Domain/AuthResult";
import RegisterInfo from "../../DTO/Domain/RegisterInfo";
import UserInfo from "../../DTO/Domain/UserInfo";
import UserUpdateInfo from "../../DTO/Domain/UserUpdateInfo";
import ApiResponse from "../../DTO/Services/ApiResponse";
import IHttpClient from "../../Infra/Interface/IHttpClient";

/**
 * Accounts and authentication on the MonexUp API
 * (see the auth API contract of spec 013).
 * `token` is optional: when omitted the `mnx.auth` session token is used.
 */
export default interface IUserService {
    init: (httpClient: IHttpClient) => void;
    register: (info: RegisterInfo) => Promise<ApiResponse<AuthResult>>;
    login: (email: string, password: string) => Promise<ApiResponse<AuthResult>>;
    getMe: (token?: string) => Promise<ApiResponse<UserInfo>>;
    update: (info: UserUpdateInfo, token?: string) => Promise<ApiResponse<UserInfo>>;
    changePassword: (currentPassword: string, newPassword: string, token?: string) => Promise<ApiResponse<void>>;
    getBySlug: (slug: string) => Promise<ApiResponse<UserInfo>>;
}
