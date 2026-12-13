import { FormEvent, useContext, useState } from "react";
import { useTranslation } from "react-i18next";
import UserContext from "../../Contexts/User/UserContext";
import MessageToast from "../../Components/MessageToast";
import { MessageToastEnum } from "../../DTO/Enum/MessageToastEnum";
import AccountPageHeader from "../../Components/Auth/AccountPageHeader";
import AuthField from "../../Components/Auth/AuthField";
import { changePasswordErrorKey, validatePassword } from "../../Infra/Validators/AccountValidators";

const FORM_ID = "change-password-form";

/**
 * PasswordPage — `/account/change-password` (and admin alias). Changes the
 * password via `POST /User/changePassword` (current + new). The session
 * stays valid after the change.
 */
export default function PasswordPage() {
    const { t } = useTranslation();
    const userContext = useContext(UserContext);

    const [currentPassword, setCurrentPassword] = useState<string>("");
    const [newPassword, setNewPassword] = useState<string>("");
    const [errors, setErrors] = useState<{ current?: string; next?: string }>({});

    const [dialog, setDialog] = useState<MessageToastEnum>(MessageToastEnum.Error);
    const [showMessage, setShowMessage] = useState<boolean>(false);
    const [messageText, setMessageText] = useState<string>("");

    const toast = (kind: MessageToastEnum, text: string) => {
        setDialog(kind);
        setMessageText(text);
        setShowMessage(true);
    };

    const handleSubmit = async (e: FormEvent) => {
        e.preventDefault();
        const currentKey = currentPassword ? null : "auth.validation.current_password_required";
        const nextKey = validatePassword(newPassword);
        setErrors({
            current: currentKey ? t(currentKey) : undefined,
            next: nextKey ? t(nextKey) : undefined,
        });
        if (currentKey || nextKey) return;

        const ret = await userContext.changePassword(currentPassword, newPassword);
        if (!ret.sucesso) {
            toast(MessageToastEnum.Error, t(changePasswordErrorKey(ret.httpStatus)));
            return;
        }
        setCurrentPassword("");
        setNewPassword("");
        toast(MessageToastEnum.Success, t("auth.password.changed"));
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
                    headingId="password-page-title"
                    title={t("change_password")}
                    crumb={t("change_password")}
                    formId={FORM_ID}
                    saving={userContext.loadingPassword}
                />

                <section aria-label={t("change_password")} className="auth-card relative p-5 sm:p-8 max-w-xl animate-fade-up">
                    <form id={FORM_ID} onSubmit={handleSubmit} noValidate className="space-y-5">
                        <AuthField
                            id="password-current"
                            label={t("auth.fields.current_password")}
                            type="password"
                            autoComplete="current-password"
                            value={currentPassword}
                            onChange={setCurrentPassword}
                            error={errors.current}
                        />
                        <AuthField
                            id="password-new"
                            label={t("auth.fields.new_password")}
                            type="password"
                            autoComplete="new-password"
                            value={newPassword}
                            onChange={setNewPassword}
                            error={errors.next}
                            hint={t("auth.validation.password_policy")}
                        />
                    </form>
                </section>
            </div>
        </main>
    );
}
