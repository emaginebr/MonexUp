import BusinessResult from "../../DTO/Business/BusinessResult";
import AuthResult from "../../DTO/Domain/AuthResult";
import RegisterInfo from "../../DTO/Domain/RegisterInfo";
import UserInfo from "../../DTO/Domain/UserInfo";
import UserUpdateInfo from "../../DTO/Domain/UserUpdateInfo";
import ApiResponse from "../../DTO/Services/ApiResponse";
import IUserService from "../../Services/Interfaces/IUserService";
import AuthFactory from "../Factory/AuthFactory";
import IUserBusiness from "../Interfaces/IUserBusiness";

let _userService: IUserService;

function ok<T>(data: T): BusinessResult<T> {
  return { sucesso: true, mensagem: "", erros: null, dataResult: data };
}

function fail<T>(resp: ApiResponse<unknown> | null, fallback: string): BusinessResult<T> {
  return {
    sucesso: false,
    mensagem: resp?.messageError || fallback,
    erros: null,
    dataResult: null,
    httpStatus: resp?.httpStatus,
  };
}

const UserBusiness: IUserBusiness = {
  init: function (userService: IUserService): void {
    _userService = userService;
  },
  register: async (info: RegisterInfo) => {
    const resp = await _userService.register(info);
    if (!resp.success || !resp.data?.token) {
      return fail<AuthResult>(resp, "Falha ao criar conta");
    }
    AuthFactory.AuthBusiness.setSession(resp.data);
    return ok(resp.data);
  },
  login: async (email: string, password: string) => {
    const resp = await _userService.login(email, password);
    if (!resp.success || !resp.data?.token) {
      return fail<AuthResult>(resp, "Falha no login");
    }
    AuthFactory.AuthBusiness.setSession(resp.data);
    return ok(resp.data);
  },
  getMe: async () => {
    const session = AuthFactory.AuthBusiness.getSession();
    if (!session) {
      return fail<UserInfo>({ httpStatus: "401", messageError: "Not logged", success: false, data: null }, "Not logged");
    }
    const resp = await _userService.getMe(session.token);
    if (!resp.success || !resp.data) {
      return fail<UserInfo>(resp, "Falha ao carregar a conta");
    }
    AuthFactory.AuthBusiness.updateUser(resp.data);
    return ok(resp.data);
  },
  update: async (info: UserUpdateInfo) => {
    const session = AuthFactory.AuthBusiness.getSession();
    if (!session) {
      return fail<UserInfo>({ httpStatus: "401", messageError: "Not logged", success: false, data: null }, "Not logged");
    }
    const resp = await _userService.update(info, session.token);
    if (!resp.success || !resp.data) {
      return fail<UserInfo>(resp, "Falha ao atualizar a conta");
    }
    AuthFactory.AuthBusiness.updateUser(resp.data);
    return ok(resp.data);
  },
  changePassword: async (currentPassword: string, newPassword: string) => {
    const session = AuthFactory.AuthBusiness.getSession();
    if (!session) {
      return fail<boolean>({ httpStatus: "401", messageError: "Not logged", success: false, data: null }, "Not logged");
    }
    const resp = await _userService.changePassword(currentPassword, newPassword, session.token);
    if (!resp.success) {
      return fail<boolean>(resp, "Falha ao trocar a senha");
    }
    return ok(true);
  },
  getBySlug: async (slug: string) => {
    const resp = await _userService.getBySlug(slug);
    if (!resp.success || !resp.data) {
      return fail<UserInfo>(resp, "Usuário não encontrado");
    }
    return ok(resp.data);
  },
};

export default UserBusiness;
