import { useTranslation } from "react-i18next";
import { Button } from "./ui/button";
import {
    Dialog,
    DialogContent,
    DialogDescription,
    DialogFooter,
    DialogHeader,
    DialogTitle,
} from "./ui/dialog";

interface IConfirmModalParam {
    show: boolean;
    title: string;
    message: string;
    onClose: () => void;
    onConfirm: () => void;
    loading?: boolean;
    confirmVariant?: string;
}

type ConfirmVariant = "default" | "primary" | "secondary" | "success" | "destructive" | "danger" | "warning" | "info" | "light" | "dark";

export default function ConfirmModal(param: IConfirmModalParam) {
    const { t } = useTranslation();

    return (
        <Dialog open={param.show} onOpenChange={(open) => { if (!open) param.onClose(); }}>
            <DialogContent size="md">
                <DialogHeader>
                    <DialogTitle>{param.title}</DialogTitle>
                    <DialogDescription>{param.message}</DialogDescription>
                </DialogHeader>
                <DialogFooter>
                    <Button variant="secondary" onClick={param.onClose}>
                        {t('cancel')}
                    </Button>
                    <Button
                        variant={(param.confirmVariant || "danger") as ConfirmVariant}
                        disabled={param.loading}
                        onClick={param.onConfirm}
                    >
                        {param.loading ? t('loading') : t('confirm')}
                    </Button>
                </DialogFooter>
            </DialogContent>
        </Dialog>
    );
}
