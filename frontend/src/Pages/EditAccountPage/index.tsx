import { FormEvent, useContext, useEffect, useState } from "react";
import { useTranslation } from "react-i18next";
import UserContext from "../../Contexts/User/UserContext";
import MessageToast from "../../Components/MessageToast";
import { MessageToastEnum } from "../../DTO/Enum/MessageToastEnum";
import AccountPageHeader from "../../Components/Auth/AccountPageHeader";
import AuthField from "../../Components/Auth/AuthField";
import {
    onlyDigits,
    updateErrorKey,
    validateIdDocument,
    validateName,
    validatePhone,
    validateSlug,
} from "../../Infra/Validators/AccountValidators";

type Field = "name" | "slug" | "phone" | "idDocument";

const FORM_ID = "edit-account-form";

/**
 * EditAccountPage — `/admin/edit-account`. Loads the account via
 * `GET /Auth/me` and saves with `PUT /User/update` (name, public nickname /
 * slug, phone, CPF/CNPJ). Email is read-only; there is no profile photo.
 */
export default function EditAccountPage() {
    const { t } = useTranslation();
    const userContext = useContext(UserContext);

    const [values, setValues] = useState<Record<Field, string>>({ name: "", slug: "", phone: "", idDocument: "" });
    const [email, setEmail] = useState<string>("");
    const [loaded, setLoaded] = useState<boolean>(false);
    const [errors, setErrors] = useState<Partial<Record<Field, string>>>({});

    const [dialog, setDialog] = useState<MessageToastEnum>(MessageToastEnum.Error);
    const [showMessage, setShowMessage] = useState<boolean>(false);
    const [messageText, setMessageText] = useState<string>("");

    const toast = (kind: MessageToastEnum, text: string) => {
        setDialog(kind);
        setMessageText(text);
        setShowMessage(true);
    };

    useEffect(() => {
        let cancelled = false;
        userContext.getMe().then((ret) => {
            if (cancelled) return;
            if (!ret.sucesso || !ret.user) {
                toast(MessageToastEnum.Error, ret.mensagemErro || t("auth.errors.generic"));
                return;
            }
            setValues({
                name: ret.user.name || "",
                slug: ret.user.slug || "",
                phone: ret.user.phone || "",
                idDocument: ret.user.idDocument || "",
            });
            setEmail(ret.user.email || "");
            setLoaded(true);
        });
        return () => {
            cancelled = true;
        };
        // eslint-disable-next-line react-hooks/exhaustive-deps
    }, []);

    const set = (field: Field) => (value: string) => setValues((v) => ({ ...v, [field]: value }));

    const handleSubmit = async (e: FormEvent) => {
        e.preventDefault();
        const slug = values.slug.trim().toLowerCase();
        const keys: Partial<Record<Field, string | null>> = {
            name: validateName(values.name),
            slug: validateSlug(slug),
            phone: validatePhone(values.phone),
            idDocument: validateIdDocument(values.idDocument),
        };
        const translated: Partial<Record<Field, string>> = {};
        (Object.keys(keys) as Field[]).forEach((f) => {
            if (keys[f]) translated[f] = t(keys[f] as string);
        });
        setErrors(translated);
        if (Object.keys(translated).length > 0) return;

        const ret = await userContext.update({
            name: values.name.trim(),
            slug,
            phone: onlyDigits(values.phone),
            idDocument: onlyDigits(values.idDocument),
        });
        if (!ret.sucesso) {
            if (ret.httpStatus === "409") {
                // Nickname already taken: show it right on the field.
                setErrors({ slug: t("auth.errors.slug_in_use") });
            }
            toast(
                MessageToastEnum.Error,
                ret.httpStatus === "400" && ret.mensagemErro ? ret.mensagemErro : t(updateErrorKey(ret.httpStatus))
            );
            return;
        }
        if (ret.user) {
            setValues({
                name: ret.user.name || "",
                slug: ret.user.slug || "",
                phone: ret.user.phone || "",
                idDocument: ret.user.idDocument || "",
            });
        }
        toast(MessageToastEnum.Success, t("auth.account.updated"));
    };

    return (
        <main className="mnx-surface-light bg-mnx-neutral-50 min-h-screen">
            <MessageToast
                dialog={dialog}
                showMessage={showMessage}
                messageText={messageText}
                onClose={() => setShowMessage(false)}
            />

            <div className="max-w-container mx-auto px-shell pt-6 pb-12">
                <AccountPageHeader
                    headingId="edit-account-page-title"
                    title={values.name.trim() || t("edit_account")}
                    crumb={t("edit_account")}
                    formId={FORM_ID}
                    saving={userContext.loadingUpdate}
                    disabled={!loaded}
                />

                <section aria-label={t("edit_account")} className="auth-card relative p-5 sm:p-8 animate-fade-up">
                    {!loaded ? (
                        <p className="text-sm text-graphite-500">{t("auth.common.loading")}</p>
                    ) : (
                        <form id={FORM_ID} onSubmit={handleSubmit} noValidate className="grid grid-cols-1 md:grid-cols-2 gap-5">
                            <AuthField
                                id="account-name"
                                className="md:col-span-2"
                                label={t("auth.fields.name")}
                                autoComplete="name"
                                value={values.name}
                                onChange={set("name")}
                                error={errors.name}
                            />
                            <AuthField
                                id="account-email"
                                label={t("auth.fields.email")}
                                type="email"
                                value={email}
                                onChange={() => undefined}
                                readOnly
                                disabled
                                hint={t("auth.account.email_readonly")}
                            />
                            <AuthField
                                id="account-slug"
                                label={t("auth.fields.slug")}
                                autoCapitalize="none"
                                spellCheck={false}
                                value={values.slug}
                                onChange={(v) => set("slug")(v.toLowerCase())}
                                error={errors.slug}
                                hint={t("auth.account.slug_hint")}
                            />
                            <AuthField
                                id="account-phone"
                                label={t("auth.fields.phone")}
                                type="tel"
                                inputMode="numeric"
                                autoComplete="tel-national"
                                value={values.phone}
                                onChange={set("phone")}
                                error={errors.phone}
                            />
                            <AuthField
                                id="account-id-document"
                                label={t("auth.fields.id_document")}
                                inputMode="numeric"
                                value={values.idDocument}
                                onChange={set("idDocument")}
                                error={errors.idDocument}
                            />
                        </form>
                    )}
                </section>
            </div>
        </main>
    );
}
