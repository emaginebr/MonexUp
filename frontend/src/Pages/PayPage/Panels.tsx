import { useTranslation } from "react-i18next";
import { Copy, ExternalLink } from "lucide-react";
import { toast } from "sonner";

import { Button } from "../../Components/ui/button";
import { Input } from "../../Components/ui/input";
import { BoletoData, PixData } from "../../types/payment";
import { copyText, formatDate } from "./payHelpers";

function useCopy() {
  const { t } = useTranslation();
  return async (value: string) => {
    const ok = await copyText(value);
    if (ok) toast.success(t("pay.copied", "Copiado!"));
    else toast.error(t("pay.copy_failed", "Não foi possível copiar. Selecione o texto e copie manualmente."));
  };
}

export function PixPanel({ pix, locale }: { pix: PixData; locale: string }) {
  const { t } = useTranslation();
  const copy = useCopy();
  return (
    <div className="space-y-4 text-center">
      <p className="text-sm text-graphite-500">
        {t("pay.pix_instructions", "Abra o app do seu banco, escolha pagar com PIX e leia o QR Code ou use o código copia e cola.")}
      </p>
      <img
        src={pix.qrCodeImage}
        alt={t("pay.pix_qr_alt", "QR Code PIX")}
        className="mx-auto h-56 w-56 rounded-lg border bg-white p-2"
      />
      <div className="space-y-2 text-left">
        <label htmlFor="pay-pix-code" className="text-sm font-medium">
          {t("pay.pix_copy_paste", "PIX copia e cola")}
        </label>
        <div className="flex gap-2">
          <Input id="pay-pix-code" readOnly value={pix.copyPaste} className="font-mono text-xs" />
          <Button type="button" onClick={() => copy(pix.copyPaste)}>
            <Copy size={16} aria-hidden="true" className="mr-1" />
            {t("pay.copy", "Copiar")}
          </Button>
        </div>
      </div>
      {pix.expiresAt && (
        <p className="text-xs text-graphite-500">
          {t("pay.pix_expires", "Válido até")} {formatDate(pix.expiresAt, locale, true)}
        </p>
      )}
      <p className="text-xs text-graphite-500" role="status">
        {t("pay.waiting_payment", "Aguardando a confirmação do pagamento...")}
      </p>
    </div>
  );
}

export function BoletoPanel({
  boleto,
  pdfUrl,
  dueDate,
  locale,
}: {
  boleto: BoletoData;
  pdfUrl: string;
  dueDate?: string | null;
  locale: string;
}) {
  const { t } = useTranslation();
  const copy = useCopy();
  return (
    <div className="space-y-4">
      <div className="space-y-2">
        <label htmlFor="pay-boleto-line" className="text-sm font-medium">
          {t("pay.boleto_line", "Linha digitável")}
        </label>
        <div className="flex gap-2">
          <Input id="pay-boleto-line" readOnly value={boleto.line} className="font-mono text-xs" />
          <Button type="button" onClick={() => copy(boleto.line)}>
            <Copy size={16} aria-hidden="true" className="mr-1" />
            {t("pay.copy", "Copiar")}
          </Button>
        </div>
      </div>
      {dueDate && (
        <p className="text-sm text-graphite-500">
          {t("pay.due_date", "Vencimento")}: {formatDate(dueDate, locale)}
        </p>
      )}
      <a
        href={pdfUrl}
        target="_blank"
        rel="noopener noreferrer"
        className="inline-flex items-center gap-2 text-sm font-medium text-orange-600 hover:underline"
      >
        <ExternalLink size={16} aria-hidden="true" />
        {t("pay.boleto_pdf", "Abrir boleto em PDF")}
      </a>
      <p className="text-xs text-graphite-500">
        {t("pay.boleto_note", "A confirmação pode levar até 2 dias úteis após o pagamento.")}
      </p>
    </div>
  );
}
