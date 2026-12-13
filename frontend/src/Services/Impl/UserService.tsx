import AuthResult from "../../DTO/Domain/AuthResult";
import RegisterInfo from "../../DTO/Domain/RegisterInfo";
import UserInfo from "../../DTO/Domain/UserInfo";
import UserUpdateInfo from "../../DTO/Domain/UserUpdateInfo";
import IHttpClient from "../../Infra/Interface/IHttpClient";
import IUserService from "../Interfaces/IUserService";

let _httpClient: IHttpClient;

const UserService: IUserService = {
    init: function (httpClient: IHttpClient): void {
        _httpClient = httpClient;
    },
    register: async (info: RegisterInfo) => {
        return await _httpClient.doPost<AuthResult>("/Auth/register", info);
    },
    login: async (email: string, password: string) => {
        return await _httpClient.doPost<AuthResult>("/Auth/login", { email, password });
    },
    getMe: async (token?: string) => {
        return await _httpClient.doGetAuth<UserInfo>("/Auth/me", token);
    },
    update: async (info: UserUpdateInfo, token?: string) => {
        return await _httpClient.doPutAuth<UserInfo>("/User/update", info, token);
    },
    changePassword: async (currentPassword: string, newPassword: string, token?: string) => {
        return await _httpClient.doPostAuth<void>(
            "/User/changePassword",
            { currentPassword, newPassword },
            token
        );
    },
    getBySlug: async (slug: string) => {
        return await _httpClient.doGet<UserInfo>(
            "/User/getBySlug/" + encodeURIComponent(slug),
            null
        );
    },
};

export default UserService;
