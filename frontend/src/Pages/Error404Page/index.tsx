import { useTranslation } from "react-i18next";
import { Link } from "react-router-dom";
import { Button } from "../../Components/ui/button";

export default function Error404Page() {

    const { t } = useTranslation();

    return (
        <div className="flex flex-row items-center justify-center" style={{ minHeight: 'calc(100vh - var(--mnx-navbar-height))' }}>
            <div className="mx-auto w-full max-w-7xl px-4">
                <div className="mx-auto w-full text-center md:w-1/2">
                    <span className="block text-8xl font-bold text-graphite-900">404</span>
                    <div className="mb-6 text-xl font-light" style={{ color: 'var(--mnx-text-secondary)' }}>{t('error404_message')}</div>
                    <Button asChild>
                        <Link to="/">{t('error404_back_to_home')}</Link>
                    </Button>
                </div>
            </div>
        </div>
    );
}
