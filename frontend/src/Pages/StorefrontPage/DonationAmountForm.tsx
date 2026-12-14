import { useEffect, useState } from "react";
import { useTranslation } from "react-i18next";
import { Dialog, DialogContent, DialogHeader, DialogTitle } from "../../Components/ui/dialog";
import { Input } from "../../Components/ui/input";
import { Label } from "../../Components/ui/label";
import { InputGroup, InputGroupText } from "../../Components/ui/input-group";
import { Alert } from "../../Components/ui/alert";
import { Button } from "../../Components/ui/button";
import { StorefrontProductInfo } from "./types";

interface DonationAmountFormProps {
    show: boolean;
    product: StorefrontProductInfo | null;
    onConfirm: (amount: number) => void;
    onClose: () => void;
}

export default function DonationAmountForm({ show, product, onConfirm, onClose }: DonationAmountFormProps) {
    const { t } = useTranslation();
    const min = product?.minimumDonationAmount ?? 0;
    const [amount, setAmount] = useState<string>("");
    const [error, setError] = useState<string>("");

    useEffect(() => {
        if (show) {
            setAmount(min > 0 ? String(min) : "");
            setError("");
        }
    }, [show, min]);

    const handleSubmit = () => {
        const value = parseFloat(amount.replace(",", "."));
        if (!amount || isNaN(value) || value <= 0) {
            setError(t("donation_amount_required"));
            return;
        }
        if (min > 0 && value < min) {
            setError(t("donation_min_warning", { min: min.toFixed(2) }));
            return;
        }
        onConfirm(value);
    };

    return (
        <Dialog open={show} onOpenChange={(open) => { if (!open) onClose(); }}>
            <DialogContent size="md" aria-describedby={undefined}>
                <DialogHeader>
                    <DialogTitle>{product?.name}</DialogTitle>
                </DialogHeader>
                <form className="space-y-2" onSubmit={(e) => { e.preventDefault(); handleSubmit(); }}>
                    <div className="mb-2">
                        <Label htmlFor="donation-amount">{t("donation_amount_label")}</Label>
                        <InputGroup>
                            <InputGroupText>R$</InputGroupText>
                            <Input
                                id="donation-amount"
                                type="text"
                                inputMode="decimal"
                                value={amount}
                                onChange={(e) => setAmount(e.target.value)}
                                autoFocus
                            />
                        </InputGroup>
                        {min > 0 && (
                            <small className="text-sm text-muted-foreground">
                                {t("donation_min_warning", { min: min.toFixed(2) })}
                            </small>
                        )}
                    </div>
                    {error && <Alert variant="danger" className="mb-2 py-2 text-sm">{error}</Alert>}
                    <div className="grid">
                        <Button type="submit" variant="success">
                            {t("btn_donate")}
                        </Button>
                    </div>
                </form>
            </DialogContent>
        </Dialog>
    );
}
