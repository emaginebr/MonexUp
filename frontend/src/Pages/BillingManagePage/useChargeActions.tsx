import { ReactNode, useState } from "react";
import { useTranslation } from "react-i18next";
import { toast } from "sonner";

import ConfirmModal from "../../Components/ConfirmModal";
import ChargeService from "../../Services/ChargeService";
import { errorMessageKey, copyText } from "../PayPage/payHelpers";

/**
 * Seller / manager actions over a charge: copy the public link, resend it by
 * email and cancel (with confirmation). `modal` must be rendered by the caller.
 */
export function useChargeActions(onChanged: () => void): {
  copyLink: (payUrl: string) => Promise<void>;
  resend: (orderId: number) => Promise<void>;
  requestCancel: (orderId: number) => void;
  modal: ReactNode;
} {
  const { t } = useTranslation();
  const [cancelId, setCancelId] = useState<number | null>(null);
  const [busy, setBusy] = useState<boolean>(false);

  const copyLink = async (payUrl: string) => {
    const ok = await copyText(payUrl);
    if (ok) toast.success(t("pay.copied", "Copiado!"));
    else toast.error(t("pay.copy_failed", "Não foi possível copiar. Selecione o texto e copie manualmente."));
  };

  const resend = async (orderId: number) => {
    const r = await ChargeService.resend(orderId);
    if (r.ok) toast.success(t("billing_link_resent", "Link reenviado por email."));
    else toast.error(t(errorMessageKey(r.code), r.message || "Não foi possível concluir a operação."));
  };

  const confirmCancel = async () => {
    if (cancelId === null) return;
    setBusy(true);
    const r = await ChargeService.cancel(cancelId);
    setBusy(false);
    setCancelId(null);
    if (r.ok) {
      toast.success(t("billing_canceled", "Cobrança cancelada."));
      onChanged();
    } else {
      toast.error(t(errorMessageKey(r.code), r.message || "Não foi possível concluir a operação."));
    }
  };

  const modal = (
    <ConfirmModal
      show={cancelId !== null}
      title={t("billing_cancel_title", "Cancelar cobrança")}
      message={t("billing_cancel_message", "O link de pagamento deixará de funcionar. Deseja continuar?")}
      loading={busy}
      onClose={() => setCancelId(null)}
      onConfirm={confirmCancel}
    />
  );

  return { copyLink, resend, requestCancel: (id: number) => setCancelId(id), modal };
}
