import { Link, useNavigate } from "react-router-dom";
import { useTranslation } from "react-i18next";
import { ArrowLeft, ChevronRight, Save } from "lucide-react";

interface AccountPageHeaderProps {
    headingId: string;
    title: string;
    crumb: string;
    /** id of the form submitted by the header "Save" button. */
    formId: string;
    saving: boolean;
    disabled?: boolean;
}

/** Header band (title, breadcrumb, back + save) of the admin account pages. */
export default function AccountPageHeader({ headingId, title, crumb, formId, saving, disabled }: AccountPageHeaderProps) {
    const { t } = useTranslation();
    const navigate = useNavigate();
    return (
        <section
            className="flex flex-row items-start sm:items-center justify-between gap-4 mb-6 lg:mb-8 animate-fade-up"
            aria-labelledby={headingId}
        >
            <div className="min-w-0">
                <div className="flex items-center gap-3">
                    <span aria-hidden="true" className="inline-block w-[2px] h-5 rounded-full bg-orange-500" />
                    <h1
                        id={headingId}
                        className="display-headline text-graphite-900 text-2xl sm:text-3xl lg:text-[2rem] leading-tight truncate max-w-[18rem] sm:max-w-[26rem] lg:max-w-[32rem]"
                    >
                        {title}
                    </h1>
                </div>
                <nav aria-label="Breadcrumb" className="mt-2 ml-[14px] text-sm">
                    <ol className="flex items-center gap-1 text-graphite-500">
                        <li>
                            <Link to="/admin/dashboard" className="hover:text-orange-600 transition-colors duration-fast">
                                {t("footer_dashboard")}
                            </Link>
                        </li>
                        <li aria-hidden="true" className="text-graphite-300">
                            <ChevronRight size={14} />
                        </li>
                        <li aria-current="page" className="font-medium text-graphite-700 truncate max-w-[14rem]">
                            {crumb}
                        </li>
                    </ol>
                </nav>
            </div>

            <div className="flex items-center gap-1.5 shrink-0">
                <button
                    type="button"
                    onClick={() => navigate("/admin/dashboard")}
                    className="inline-flex h-9 items-center gap-2 px-3 rounded-md border border-mnx-neutral-300 text-sm font-semibold text-graphite-700 hover:border-graphite-900 hover:bg-mnx-neutral-100 transition-colors duration-fast"
                >
                    <ArrowLeft size={16} aria-hidden="true" />
                    {t("back_button")}
                </button>
                <button
                    type="submit"
                    form={formId}
                    disabled={saving || disabled}
                    className="cta-primary inline-flex h-9 items-center gap-2 px-4 rounded-md bg-orange-500 hover:bg-orange-600 text-white text-sm font-semibold shadow-glow-md transition-colors duration-fast disabled:opacity-60 disabled:cursor-not-allowed disabled:hover:bg-orange-500"
                >
                    {saving ? (
                        t("auth.common.loading")
                    ) : (
                        <>
                            <Save size={16} aria-hidden="true" />
                            {t("save_button")}
                        </>
                    )}
                </button>
            </div>
        </section>
    );
}
