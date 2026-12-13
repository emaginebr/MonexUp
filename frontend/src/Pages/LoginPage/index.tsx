import { FormEvent, useContext, useState } from "react";
import { Link, useNavigate, useSearchParams } from "react-router-dom";
import { useTranslation } from "react-i18next";
import AuthContext from "../../Contexts/Auth/AuthContext";
import NetworkContext from "../../Contexts/Network/NetworkContext";
import AuthShell from "../../Components/Auth/AuthShell";
import AuthField, { authLink, authPrimaryButton } from "../../Components/Auth/AuthField";
import { loginErrorKey, validateEmail } from "../../Infra/Validators/AccountValidators";

/**
 * LoginPage — `/login` and `/account/login`. Authenticates against
 * `POST /Auth/login` of the MonexUp API (session stored in `mnx.auth`).
 */
export default function LoginPage() {
    const { t } = useTranslation();
    const navigate = useNavigate();
    const [queryParams] = useSearchParams();
    const authContext = useContext(AuthContext);
    const networkContext = useContext(NetworkContext);

    const [email, setEmail] = useState<string>("");
    const [password, setPassword] = useState<string>("");
    const [fieldErrors, setFieldErrors] = useState<{ email?: string; password?: string }>({});
    const [formError, setFormError] = useState<string>("");

    const getReturnUrl = () => {
        const returnUrl = queryParams.get("returnUrl");
        // Only same-origin relative paths are accepted as return URLs.
        if (returnUrl && returnUrl.startsWith("/") && !returnUrl.startsWith("//")) {
            return returnUrl;
        }
        return "/admin/dashboard";
    };

    const handleSubmit = async (e: FormEvent) => {
        e.preventDefault();
        setFormError("");
        const emailError = validateEmail(email);
        const passwordError = password ? null : "auth.validation.password_required";
        setFieldErrors({
            email: emailError ? t(emailError) : undefined,
            password: passwordError ? t(passwordError) : undefined,
        });
        if (emailError || passwordError) return;

        const ret = await authContext.loginWithEmail(email.trim(), password);
        if (!ret.sucesso) {
            setFormError(t(loginErrorKey(ret.httpStatus)));
            return;
        }
        const netRet = await networkContext.listByUser();
        if (!netRet.sucesso) {
            console.warn("LoginPage: falha ao carregar as redes do usuário", netRet.mensagemErro);
        }
        navigate(getReturnUrl());
    };

    return (
        <AuthShell
            headingId="login-heading"
            eyebrow={t("auth.login.eyebrow")}
            title={t("auth.login.title")}
            subtitle={t("auth.login.subtitle")}
            footer={
                <>
                    {t("auth.login.no_account")}{" "}
                    <Link to="/account/new-account" className={authLink}>
                        {t("auth.login.create_account")}
                    </Link>
                </>
            }
        >
            <form onSubmit={handleSubmit} noValidate className="space-y-5">
                {formError && (
                    <div role="alert" className="rounded-md border border-red-200 bg-red-50 px-3.5 py-3 text-sm text-red-700">
                        {formError}
                    </div>
                )}
                <AuthField
                    id="login-email"
                    label={t("auth.fields.email")}
                    type="email"
                    autoComplete="email"
                    inputMode="email"
                    value={email}
                    onChange={setEmail}
                    error={fieldErrors.email}
                    autoFocus
                />
                <AuthField
                    id="login-password"
                    label={t("auth.fields.password")}
                    type="password"
                    autoComplete="current-password"
                    value={password}
                    onChange={setPassword}
                    error={fieldErrors.password}
                />
                <div className="flex justify-end -mt-2">
                    <Link to="/account/recovery-password" className={"text-sm " + authLink}>
                        {t("auth.login.forgot_password")}
                    </Link>
                </div>
                <button type="submit" className={authPrimaryButton} disabled={authContext.loading}>
                    {authContext.loading ? t("auth.common.loading") : t("auth.login.submit")}
                </button>
            </form>
        </AuthShell>
    );
}
