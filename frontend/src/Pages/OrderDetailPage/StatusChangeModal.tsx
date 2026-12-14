import { useEffect, useState } from "react";
import { useTranslation } from "react-i18next";
import { Dialog, DialogContent, DialogFooter, DialogHeader, DialogTitle } from "../../Components/ui/dialog";
import { Button } from "../../Components/ui/button";
import { Label } from "../../Components/ui/label";
import { Select } from "../../Components/ui/select";

import { OrderStatusEnum } from "../../DTO/Enum/OrderStatusEnum";

/**
 * StatusChangeModal — Radix Dialog (ui/dialog) used inside /admin/orders/:id.
 * Kept intentionally simple (no scoped CSS): admin surface already provides
 * the visual chrome, so this modal focuses on a single select + save.
 */

interface Props {
    show: boolean;
    currentStatus: OrderStatusEnum;
    submitting: boolean;
    onClose: () => void;
    onSubmit: (newStatus: OrderStatusEnum) => void;
}

export default function StatusChangeModal({
    show,
    currentStatus,
    submitting,
    onClose,
    onSubmit,
}: Props) {
    const { t } = useTranslation();

    const [selected, setSelected] = useState<OrderStatusEnum>(currentStatus);

    // Reseed the local selection each time the modal reopens so the
    // dropdown always reflects the currently-loaded order's status.
    useEffect(() => {
        if (show) setSelected(currentStatus);
    }, [show, currentStatus]);

    const handleClose = () => {
        if (submitting) return;
        onClose();
    };

    const handleSave = () => {
        onSubmit(selected);
    };

    const statusOptions: { value: OrderStatusEnum; labelKey: string }[] = [
        { value: OrderStatusEnum.Incoming, labelKey: "order_status_incoming" },
        { value: OrderStatusEnum.Active, labelKey: "order_status_active" },
        { value: OrderStatusEnum.Suspended, labelKey: "order_status_suspended" },
        { value: OrderStatusEnum.Finished, labelKey: "order_status_finished" },
        { value: OrderStatusEnum.Expired, labelKey: "order_status_expired" },
    ];

    return (
        <Dialog open={show} onOpenChange={(open) => { if (!open) handleClose(); }}>
            <DialogContent
                size="md"
                showClose={!submitting}
                aria-describedby={undefined}
                onInteractOutside={(e) => e.preventDefault()}
                onEscapeKeyDown={(e) => { if (submitting) e.preventDefault(); }}
            >
                <DialogHeader>
                    <DialogTitle>
                        {t("orderDetailPage.change_status_modal_title", "Alterar status da assinatura")}
                    </DialogTitle>
                </DialogHeader>
                <div className="space-y-1">
                    <Label htmlFor="order-status-select">
                        {t("orderDetailPage.change_status_label", "Novo status")}
                    </Label>
                    <Select
                        id="order-status-select"
                        value={selected}
                        onChange={(e) => setSelected(Number(e.target.value) as OrderStatusEnum)}
                        disabled={submitting}
                    >
                        {statusOptions.map((opt) => (
                            <option key={opt.value} value={opt.value}>
                                {t(opt.labelKey)}
                            </option>
                        ))}
                    </Select>
                </div>
                <DialogFooter>
                    <Button
                        variant="outline-secondary"
                        onClick={handleClose}
                        disabled={submitting}
                    >
                        {t("orderDetailPage.change_status_cancel", "Cancelar")}
                    </Button>
                    <Button onClick={handleSave} disabled={submitting}>
                        {submitting
                            ? t("loading")
                            : t("orderDetailPage.change_status_save", "Salvar")}
                    </Button>
                </DialogFooter>
            </DialogContent>
        </Dialog>
    );
}
