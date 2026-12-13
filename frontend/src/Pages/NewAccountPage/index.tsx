import { FormEvent, useContext, useState } from "react";
import { Link, useNavigate } from "react-router-dom";
import { useTranslation } from "react-i18next";
import UserContext from "../../Contexts/User/UserContext";
import NetworkContext from "../../Contexts/Network/NetworkContext";
import AuthShell from "../../Components/Auth/AuthShell";
import AuthField, { authLink, authPrimaryButton } from "../../Components/Auth/AuthField";
import {
    onlyDigits,
    registerErrorKey,
    validateEmail,
    validateIdDocument,
    validateName,
    validatePassword,
    validatePhone,
} from "../../Infra/Validators/AccountValidators";

type Field = "name" | "email" | "phone" | "idDocument" | "password";

/**
 * NewAccountPage — `/account/new-account`. Creates the account through
 * `POST /Auth/register`; the API returns the session, so the user lands
 * logged in on the dashboard.
 */
export default function NewAccountPage() {
    const { t } = useTranslation();
    const navigate = useNavigate();
    const userContext = useContext(UserContext);
    const networkContext = useContext(NetworkContext);

    const [values, setValues] = useState<Record<Field, string>>({
        name: "",
        email: "",
        phone: "",
        idDocument: "",
        password: "",
    });
    const [errors, setErrors] = useState<Partial<Record<Field, string>>>({});
    const [formError, setFormError] = useState<string>("");

    const set = (field: Field) => (value: string) => setValues((v) => ({ ...v, [field]: value }));

    const handleSubmit = async (e: FormEvent) => {
        e.preventDefault();
        setFormError("");
        const keys: Partial<Record<Field, string | null>> = {
            name: validateName(values.name),
            email: validateEmail(values.email),
            phone: validatePhone(values.phone),
            idDocument: validateIdDocument(values.idDocument),
            password: validatePassword(values.password),
        };
        const translated: Partial<Record<Field, string>> = {};
        (Object.keys(keys) as Field[]).forEach((f) => {
            if (keys[f]) translated[f] = t(keys[f] as string);
        });
        setErrors(translated);
        if (Object.keys(translated).length > 0) return;

        const ret = await userContext.insert({
            name: values.name.trim(),
            email: values.email.trim(),
            phone: onlyDigits(values.phone),
            idDocument: onlyDigits(values.idDocument),
            password: values.password,
        });
        if (!ret.sucesso) {
            // 400 carries the server's validation reason; other statuses map to i18n.
            setFormError(
                ret.httpStatus === "400" && ret.mensagemErro
                    ? ret.mensagemErro
                    : t(registerErrorKey(ret.httpStatus))
            );
            return;
        }
        const netRet = await networkContext.listByUser();
        if (!netRet.sucesso) {
            console.warn("NewAccountPage: falha ao carregar as redes do usuário", netRet.mensagemErro);
        }
        navigate("/admin/dashboard");
    };

    return (
        <AuthShell
            headingId="new-account-heading"
            eyebrow={t("auth.register.eyebrow")}
            title={t("auth.register.title")}
            subtitle={t("auth.register.subtitle")}
            footer={
                <>
                    {t("auth.register.has_account")}{" "}
                    <Link to="/account/login" className={authLink}>
                        {t("auth.register.sign_in")}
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
                    id="register-name"
                    label={t("auth.fields.name")}
                    autoComplete="name"
                    value={values.name}
                    onChange={set("name")}
                    error={errors.name}
                    autoFocus
                />
                <AuthField
                    id="register-email"
                    label={t("auth.fields.email")}
                    type="email"
                    autoComplete="email"
                    inputMode="email"
                    value={values.email}
                    onChange={set("email")}
                    error={errors.email}
                />
                <div className="grid grid-cols-1 sm:grid-cols-2 gap-5">
                    <AuthField
                        id="register-phone"
                        label={t("auth.fields.phone")}
                        type="tel"
                        autoComplete="tel-national"
                        inputMode="numeric"
                        placeholder="11999998888"
                        value={values.phone}
                        onChange={set("phone")}
                        error={errors.phone}
                    />
                    <AuthField
                        id="register-id-document"
                        label={t("auth.fields.id_document")}
                        inputMode="numeric"
                        value={values.idDocument}
                        onChange={set("idDocument")}
                        error={errors.idDocument}
                    />
                </div>
                <AuthField
                    id="register-password"
                    label={t("auth.fields.password")}
                    type="password"
                    autoComplete="new-password"
                    value={values.password}
                    onChange={set("password")}
                    error={errors.password}
                    hint={t("auth.validation.password_policy")}
                />
                <button type="submit" className={authPrimaryButton} disabled={userContext.loadingUpdate}>
                    {userContext.loadingUpdate ? t("auth.common.loading") : t("auth.register.submit")}
                </button>
            </form>
        </AuthShell>
    );
}
