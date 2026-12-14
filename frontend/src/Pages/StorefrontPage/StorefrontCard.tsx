import { useTranslation } from "react-i18next";
import { Card, CardContent } from "../../Components/ui/card";
import { Button } from "../../Components/ui/button";
import { StorefrontProductInfo, isDonation } from "./types";

interface StorefrontCardProps {
    product: StorefrontProductInfo;
    onAction: (product: StorefrontProductInfo) => void;
    disabled?: boolean;
}

const fmtBrl = (value: number) =>
    new Intl.NumberFormat("pt-BR", { style: "currency", currency: "BRL" }).format(value || 0);

const truncate = (text: string, max = 110) => {
    if (!text) return "";
    return text.length > max ? text.substring(0, max).trim() + "..." : text;
};

export default function StorefrontCard({ product, onAction, disabled }: StorefrontCardProps) {
    const { t } = useTranslation();
    const donation = isDonation(product);
    const label = donation ? t("btn_donate") : t("btn_buy");
    const variant = donation ? "success" : "primary";

    return (
        <Card className="h-full overflow-hidden">
            <div
                style={{
                    aspectRatio: "1 / 1",
                    overflow: "hidden",
                    background: "#f8fafc",
                    display: "flex",
                    alignItems: "center",
                    justifyContent: "center",
                }}
            >
                {product.imageUrl ? (
                    <img
                        loading="lazy"
                        src={product.imageUrl}
                        alt={product.name}
                        style={{ width: "100%", height: "100%", objectFit: "cover" }}
                    />
                ) : (
                    <span className="text-sm text-muted-foreground">—</span>
                )}
            </div>
            <CardContent className="flex flex-col pt-4">
                <h5 className="mb-1 text-lg font-semibold">
                    {product.name}
                </h5>
                <p className="mb-4 flex-grow text-sm text-muted-foreground">
                    {truncate(product.description)}
                </p>
                <div className="mt-2 flex items-center justify-between">
                    <strong className="text-xl">{fmtBrl(product.price)}</strong>
                    <Button
                        variant={variant}
                        onClick={() => onAction(product)}
                        disabled={disabled}
                    >
                        {label}
                    </Button>
                </div>
            </CardContent>
        </Card>
    );
}
