import { useTranslation } from "react-i18next";

// US5 stub — implementação completa na Phase 7 (admin-only via RequireAdmin no router)
export default function FilterManagePage() {
    const { t } = useTranslation();
    return (
        <div className="mx-auto w-full max-w-7xl px-4 py-4">
            <h2 className="mb-4 text-3xl font-bold">{t("admin_filter_title", "Filtros (admin)")}</h2>
            <p className="text-muted-foreground">Em construção (US5)</p>
        </div>
    );
}
