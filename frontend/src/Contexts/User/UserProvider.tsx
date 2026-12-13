import { useCallback, useState } from "react";
import IUserProvider from "../../DTO/Contexts/IUserProvider";
import UserContext from "./UserContext";
import UserInfo from "../../DTO/Domain/UserInfo";
import RegisterInfo from "../../DTO/Domain/RegisterInfo";
import UserUpdateInfo from "../../DTO/Domain/UserUpdateInfo";
import ProviderResult from "../../DTO/Contexts/ProviderResult";
import UserProviderResult from "../../DTO/Contexts/UserProviderResult";
import BusinessResult from "../../DTO/Business/BusinessResult";
import UserFactory from "../../Business/Factory/UserFactory";

function toProviderResult(ret: BusinessResult<unknown>, successMessage: string): ProviderResult {
    return {
        sucesso: ret.sucesso,
        mensagemErro: ret.sucesso ? "" : ret.mensagem,
        mensagemSucesso: ret.sucesso ? successMessage : "",
        httpStatus: ret.httpStatus,
    };
}

export default function UserProvider(props: any) {
    const [loading, setLoading] = useState<boolean>(false);
    const [loadingUpdate, setLoadingUpdate] = useState<boolean>(false);
    const [loadingPassword, setLoadingPassword] = useState<boolean>(false);
    const [user, _setUser] = useState<UserInfo>(null);

    const setUser = useCallback((value: UserInfo) => _setUser(value), []);

    const getMe = useCallback(async (): Promise<UserProviderResult> => {
        setLoading(true);
        try {
            const ret = await UserFactory.UserBusiness.getMe();
            if (ret.sucesso) _setUser(ret.dataResult);
            return { ...toProviderResult(ret, "User loaded"), user: ret.dataResult };
        } finally {
            setLoading(false);
        }
    }, []);

    const getBySlug = useCallback(async (slug: string): Promise<UserProviderResult> => {
        setLoading(true);
        try {
            const ret = await UserFactory.UserBusiness.getBySlug(slug);
            if (ret.sucesso) _setUser(ret.dataResult);
            return { ...toProviderResult(ret, "User loaded"), user: ret.dataResult };
        } finally {
            setLoading(false);
        }
    }, []);

    const insert = useCallback(async (info: RegisterInfo): Promise<UserProviderResult> => {
        setLoadingUpdate(true);
        try {
            const ret = await UserFactory.UserBusiness.register(info);
            if (ret.sucesso) _setUser(ret.dataResult.user);
            return { ...toProviderResult(ret, "Account created"), user: ret.dataResult?.user };
        } finally {
            setLoadingUpdate(false);
        }
    }, []);

    const update = useCallback(async (info: UserUpdateInfo): Promise<UserProviderResult> => {
        setLoadingUpdate(true);
        try {
            const ret = await UserFactory.UserBusiness.update(info);
            if (ret.sucesso) _setUser(ret.dataResult);
            return { ...toProviderResult(ret, "User updated"), user: ret.dataResult };
        } finally {
            setLoadingUpdate(false);
        }
    }, []);

    const loginWithEmail = useCallback(async (email: string, password: string): Promise<UserProviderResult> => {
        setLoading(true);
        try {
            const ret = await UserFactory.UserBusiness.login(email, password);
            if (ret.sucesso) _setUser(ret.dataResult.user);
            return { ...toProviderResult(ret, "User logged"), user: ret.dataResult?.user };
        } finally {
            setLoading(false);
        }
    }, []);

    const changePassword = useCallback(async (currentPassword: string, newPassword: string): Promise<ProviderResult> => {
        setLoadingPassword(true);
        try {
            const ret = await UserFactory.UserBusiness.changePassword(currentPassword, newPassword);
            return toProviderResult(ret, "Password changed");
        } finally {
            setLoadingPassword(false);
        }
    }, []);

    const userProviderValue: IUserProvider = {
        loading,
        loadingUpdate,
        loadingPassword,
        user,
        setUser,
        getMe,
        getBySlug,
        insert,
        update,
        loginWithEmail,
        changePassword,
    };

    return (
        <UserContext.Provider value={userProviderValue}>
            {props.children}
        </UserContext.Provider>
    );
}
