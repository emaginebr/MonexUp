import { Link } from "react-router-dom";
import { useTranslation } from "react-i18next";
import AuthShell from "../../Components/Auth/AuthShell";
import { authPrimaryButton } from "../../Components/Auth/AuthField";

/**
 * RecoveryPage — `/account/recovery-password`. Password recovery by email is
 * not available in the MonexUp own authentication (out of scope of spec 013);
 * the page only informs that and links back to the login.
 */
export default function RecoveryPage() {
    const { t } = useTranslation();
    return (
        <AuthShell
            headingId="recovery-heading"
            eyebrow={t("auth.unavailable.eyebrow")}
            title={t("auth.unavailable.recovery_title")}
            subtitle={t("auth.unavailable.message")}
        >
            <Link to="/account/login" className={authPrimaryButton}>
                {t("auth.unavailable.back_to_login")}
            </Link>
        </AuthShell>
    );
}
