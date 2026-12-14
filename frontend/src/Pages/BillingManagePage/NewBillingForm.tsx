import { useContext, useState } from "react";
import { useTranslation } from "react-i18next";
import { Copy } from "lucide-react";
import { toast } from "sonner";

import NetworkContext from "../../Contexts/Network/NetworkContext";
import { Button } from "../../Components/ui/button";
import { Card, CardContent } from "../../Components/ui/card";
import { Input } from "../../Components/ui/input";
import { Label } from "../../Components/ui/label";
import { Select } from "../../Components/ui/select";
import ChargeService from "../../Services/ChargeService";
import { CHARGE_FREQUENCIES, ChargeFrequency, MIN_CHARGE_AMOUNT } from "../../types/payment";
import { copyText, errorMessageKey } from "../PayPage/payHelpers";

interface Props {
  onCancel: () => void;
  onSuccess: (msg: string) => void;
  onError: (msg: string) => void;
}

const FREQUENCY_KEYS: Record<ChargeFrequency, [string, string]> = {
  0: ["billing_frequency_once", "Avulsa"],
  1: ["billing_frequency_monthly", "Mensal"],
  3: ["billing_frequency_quarterly", "Trimestral"],
  6: ["billing_frequency_semiannual", "Semestral"],
  12: ["billing_frequency_annual", "Anual"],
};

function todayIso(): string {
  return new Date().toISOString().slice(0, 10);
}

export default function NewBillingForm(props: Props) {
  const { t } = useTranslation();
  const networkContext = useContext(NetworkContext);

  const [customerName, setCustomerName] = useState<string>("");
  const [customerEmail, setCustomerEmail] = useState<string>("");
  const [customerDocument, setCustomerDocument] = useState<string>("");
  const [customerPhone, setCustomerPhone] = useState<string>("");
  const [description, setDescription] = useState<string>("");
  const [amount, setAmount] = useState<string>("");
  const [frequency, setFrequency] = useState<ChargeFrequency>(0);
  const [startDate, setStartDate] = useState<string>(todayIso());
  const [submitting, setSubmitting] = useState<boolean>(false);
  const [payUrl, setPayUrl] = useState<string | null>(null);

  const network = networkContext?.network;
  if (!network) return null;

  const amountValue = parseFloat(amount.replace(",", "."));

  const submit = async () => {
    const docDigits = customerDocument.replace(/\D/g, "");
    if (
      !customerName.trim() ||
      !customerEmail.trim() ||
      !description.trim() ||
      (docDigits.length !== 11 && docDigits.length !== 14) ||
      !isFinite(amountValue) ||
      amountValue < MIN_CHARGE_AMOUNT
    ) {
      props.onError(t("billing_form_invalid", "Preencha todos os campos obrigatórios."));
      return;
    }
    setSubmitting(true);
    const ret = await ChargeService.create({
      networkId: network.networkId,
      customerName: customerName.trim(),
      customerEmail: customerEmail.trim(),
      customerDocument: docDigits,
      customerPhone: customerPhone.replace(/\D/g, "") || undefined,
      description: description.trim(),
      amount: Math.round(amountValue * 100) / 100,
      frequency,
      startDate: frequency > 0 ? startDate : undefined,
    });
    setSubmitting(false);
    if (ret.ok && ret.data) {
      setPayUrl(ret.data.payUrl);
      props.onSuccess(t("billing_created", "Cobrança criada."));
    } else {
      props.onError(t(errorMessageKey(ret.code), "Não foi possível criar a cobrança."));
    }
  };

  const copyLink = async () => {
    if (!payUrl) return;
    const ok = await copyText(payUrl);
    if (ok) toast.success(t("pay.copied", "Copiado!"));
  };

  if (payUrl) {
    return (
      <Card>
        <CardContent className="space-y-4 pt-6">
          <h5 className="font-display text-lg font-semibold">
            {t("billing_link_ready", "Link de pagamento")}
          </h5>
          <p className="text-sm text-graphite-500">
            {t("billing_link_hint", "Envie este link ao cliente para ele escolher a forma de pagamento.")}
          </p>
          <div className="flex items-center gap-2">
            <Input readOnly value={payUrl} aria-label={t("billing_link_ready", "Link de pagamento")} />
            <Button type="button" onClick={copyLink}>
              <Copy size={16} aria-hidden="true" className="mr-1" />
              {t("pay.copy", "Copiar")}
            </Button>
          </div>
          <Button variant="link" className="mt-2" onClick={props.onCancel}>
            {t("billing_close", "Fechar")}
          </Button>
        </CardContent>
      </Card>
    );
  }

  return (
    <Card>
      <CardContent className="space-y-4 pt-6">
        <h5 className="font-display text-lg font-semibold">{t("billing_new", "Nova cobrança")}</h5>

        <div className="space-y-1">
          <Label>{t("billing_customer_name", "Nome do cliente")}</Label>
          <Input type="text" value={customerName} onChange={(e) => setCustomerName(e.target.value)} />
        </div>

        <div className="space-y-1">
          <Label>{t("billing_customer_email", "Email do cliente")}</Label>
          <Input type="email" value={customerEmail} onChange={(e) => setCustomerEmail(e.target.value)} />
        </div>

        <div className="grid grid-cols-1 gap-4 md:grid-cols-6">
          <div className="space-y-1 md:col-span-3">
            <Label>{t("billing_customer_document", "CPF/CNPJ")}</Label>
            <Input
              type="text"
              inputMode="numeric"
              value={customerDocument}
              onChange={(e) => setCustomerDocument(e.target.value.replace(/\D/g, "").slice(0, 14))}
              maxLength={14}
            />
          </div>
          <div className="space-y-1 md:col-span-3">
            <Label>{t("billing_customer_phone_optional", "Telefone (opcional)")}</Label>
            <Input type="text" value={customerPhone} onChange={(e) => setCustomerPhone(e.target.value)} />
          </div>
        </div>

        <div className="space-y-1">
          <Label>{t("billing_item_description", "Descrição")}</Label>
          <Input
            type="text"
            maxLength={250}
            value={description}
            onChange={(e) => setDescription(e.target.value)}
          />
        </div>

        <div className="grid grid-cols-1 gap-4 md:grid-cols-6">
          <div className="space-y-1 md:col-span-2">
            <Label>{t("billing_unit_price", "Valor (R$)")}</Label>
            <Input
              type="number"
              step="0.01"
              min={MIN_CHARGE_AMOUNT}
              value={amount}
              onChange={(e) => setAmount(e.target.value)}
            />
            <p className="text-xs text-graphite-500">
              {t("billing_min_amount", "Valor mínimo: R$ 5,00")}
            </p>
          </div>
          <div className="space-y-1 md:col-span-2">
            <Label>{t("billing_frequency_label", "Periodicidade")}</Label>
            <Select
              value={frequency}
              onChange={(e) => setFrequency(parseInt(e.target.value, 10) as ChargeFrequency)}
            >
              {CHARGE_FREQUENCIES.map((f) => (
                <option key={f} value={f}>
                  {t(FREQUENCY_KEYS[f][0], FREQUENCY_KEYS[f][1])}
                </option>
              ))}
            </Select>
          </div>
          {frequency > 0 && (
            <div className="space-y-1 md:col-span-2">
              <Label>{t("billing_start_date", "Início da cobrança")}</Label>
              <Input
                type="date"
                min={todayIso()}
                value={startDate}
                onChange={(e) => setStartDate(e.target.value)}
              />
            </div>
          )}
        </div>

        <div className="flex gap-2 pt-2">
          <Button type="button" onClick={submit} disabled={submitting}>
            {submitting ? t("billing_creating", "Criando...") : t("billing_create", "Criar cobrança")}
          </Button>
          <Button type="button" variant="outline" onClick={props.onCancel} disabled={submitting}>
            {t("billing_cancel", "Cancelar")}
          </Button>
        </div>
      </CardContent>
    </Card>
  );
}
