import { useTranslation } from "react-i18next";
import { Label } from "../../ui/label";
import { Select } from "../../ui/select";
import { useActiveNetwork } from "../../../Hooks/useActiveNetwork";

export default function NetworkSwitcher() {
    const { t } = useTranslation();
    const { activeNetwork, availableNetworks, setActiveNetwork } = useActiveNetwork();

    if (availableNetworks.length < 2) return null;

    return (
        <div className="flex items-center gap-2">
            <Label className="mb-0 text-sm" htmlFor="admin-network-switcher">{t("admin_network_switcher_label", "Rede ativa")}</Label>
            <Select
                id="admin-network-switcher"
                className="h-9 min-w-50 w-auto"
                value={activeNetwork?.networkId ?? ""}
                onChange={(e) => setActiveNetwork(Number(e.target.value))}
            >
                {availableNetworks.map((un) => (
                    <option key={un.networkId} value={un.networkId}>
                        {un.network?.name ?? `#${un.networkId}`}
                    </option>
                ))}
            </Select>
        </div>
    );
}
