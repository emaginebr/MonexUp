import { Link } from "react-router-dom";
import { useTranslation } from "react-i18next";
import AuthShell from "../../Components/Auth/AuthShell";
import { authPrimaryButton } from "../../Components/Auth/AuthField";

/**
 * ResetPasswordPage — `/account/reset-password`. Reset links from the old
 * provider no longer work and recovery is not available; the page only
 * informs that and links back to the login.
 */
export default function ResetPasswordPage() {
    const { t } = useTranslation();
    return (
        <AuthShell
            headingId="reset-heading"
            eyebrow={t("auth.unavailable.eyebrow")}
            title={t("auth.unavailable.reset_title")}
            subtitle={t("auth.unavailable.message")}
        >
            <Link to="/account/login" className={authPrimaryButton}>
                {t("auth.unavailable.back_to_login")}
            </Link>
        </AuthShell>
    );
}
