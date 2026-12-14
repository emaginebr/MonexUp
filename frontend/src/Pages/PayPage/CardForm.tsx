import { useState } from "react";
import { useTranslation } from "react-i18next";

import { Button } from "../../Components/ui/button";
import { Input } from "../../Components/ui/input";
import { Label } from "../../Components/ui/label";
import { CardData, CardHolderData } from "../../types/payment";
import { onlyDigits, parseExpiry } from "./payHelpers";

interface Props {
  submitLabel: string;
  submitting: boolean;
  /** Resolves when the request ended; the form is cleared afterwards, success or not. */
  onSubmit: (card: CardData, holder: CardHolderData) => Promise<void>;
  onInvalid: () => void;
}

interface FormState {
  holderName: string;
  number: string;
  expiry: string;
  ccv: string;
  name: string;
  email: string;
  document: string;
  postalCode: string;
  addressNumber: string;
  phone: string;
}

const EMPTY: FormState = {
  holderName: "",
  number: "",
  expiry: "",
  ccv: "",
  name: "",
  email: "",
  document: "",
  postalCode: "",
  addressNumber: "",
  phone: "",
};

/**
 * Card form. Sensitive values live ONLY in this component's local state:
 * never in a context, storage, URL or log. They are wiped right after submit.
 */
export default function CardForm({ submitLabel, submitting, onSubmit, onInvalid }: Props) {
  const { t } = useTranslation();
  const [f, setF] = useState<FormState>(EMPTY);

  const set = (key: keyof FormState) => (e: React.ChangeEvent<HTMLInputElement>) =>
    setF((prev) => ({ ...prev, [key]: e.target.value }));

  const submit = async (e: React.FormEvent) => {
    e.preventDefault();
    const expiry = parseExpiry(f.expiry);
    const number = onlyDigits(f.number);
    const ccv = onlyDigits(f.ccv);
    const doc = onlyDigits(f.document);
    if (
      !f.holderName.trim() ||
      number.length < 13 ||
      !expiry ||
      ccv.length < 3 ||
      !f.name.trim() ||
      !f.email.trim() ||
      (doc.length !== 11 && doc.length !== 14) ||
      onlyDigits(f.postalCode).length !== 8 ||
      !f.addressNumber.trim() ||
      onlyDigits(f.phone).length < 10
    ) {
      onInvalid();
      return;
    }
    const card: CardData = {
      holderName: f.holderName.trim(),
      number,
      expiryMonth: expiry.month,
      expiryYear: expiry.year,
      ccv,
    };
    const holder: CardHolderData = {
      name: f.name.trim(),
      email: f.email.trim(),
      document: doc,
      postalCode: onlyDigits(f.postalCode),
      addressNumber: f.addressNumber.trim(),
      phone: onlyDigits(f.phone),
    };
    try {
      await onSubmit(card, holder);
    } finally {
      setF(EMPTY);
    }
  };

  return (
    <form onSubmit={submit} className="space-y-4" autoComplete="off" noValidate>
      <fieldset className="space-y-3" disabled={submitting}>
        <legend className="mb-1 text-sm font-semibold">{t("pay.card_data", "Dados do cartão")}</legend>
        <div className="space-y-1">
          <Label htmlFor="pay-card-holder">{t("pay.card_holder", "Nome impresso no cartão")}</Label>
          <Input id="pay-card-holder" autoComplete="cc-name" value={f.holderName} onChange={set("holderName")} />
        </div>
        <div className="space-y-1">
          <Label htmlFor="pay-card-number">{t("pay.card_number", "Número do cartão")}</Label>
          <Input
            id="pay-card-number"
            inputMode="numeric"
            autoComplete="cc-number"
            maxLength={23}
            value={f.number}
            onChange={set("number")}
          />
        </div>
        <div className="grid grid-cols-2 gap-3">
          <div className="space-y-1">
            <Label htmlFor="pay-card-expiry">{t("pay.card_expiry", "Validade (MM/AA)")}</Label>
            <Input
              id="pay-card-expiry"
              inputMode="numeric"
              autoComplete="cc-exp"
              placeholder="MM/AA"
              maxLength={7}
              value={f.expiry}
              onChange={set("expiry")}
            />
          </div>
          <div className="space-y-1">
            <Label htmlFor="pay-card-ccv">{t("pay.card_cvv", "CVV")}</Label>
            <Input
              id="pay-card-ccv"
              inputMode="numeric"
              autoComplete="cc-csc"
              maxLength={4}
              value={f.ccv}
              onChange={set("ccv")}
            />
          </div>
        </div>
      </fieldset>

      <fieldset className="space-y-3" disabled={submitting}>
        <legend className="mb-1 text-sm font-semibold">{t("pay.holder_data", "Dados do titular")}</legend>
        <div className="space-y-1">
          <Label htmlFor="pay-holder-name">{t("pay.holder_name", "Nome completo")}</Label>
          <Input id="pay-holder-name" autoComplete="name" value={f.name} onChange={set("name")} />
        </div>
        <div className="space-y-1">
          <Label htmlFor="pay-holder-email">{t("pay.holder_email", "Email")}</Label>
          <Input id="pay-holder-email" type="email" autoComplete="email" value={f.email} onChange={set("email")} />
        </div>
        <div className="grid grid-cols-1 gap-3 sm:grid-cols-2">
          <div className="space-y-1">
            <Label htmlFor="pay-holder-doc">{t("pay.holder_document", "CPF/CNPJ")}</Label>
            <Input
              id="pay-holder-doc"
              inputMode="numeric"
              maxLength={18}
              value={f.document}
              onChange={set("document")}
            />
          </div>
          <div className="space-y-1">
            <Label htmlFor="pay-holder-phone">{t("pay.holder_phone", "Telefone")}</Label>
            <Input id="pay-holder-phone" inputMode="tel" autoComplete="tel" value={f.phone} onChange={set("phone")} />
          </div>
          <div className="space-y-1">
            <Label htmlFor="pay-holder-zip">{t("pay.holder_postal_code", "CEP")}</Label>
            <Input
              id="pay-holder-zip"
              inputMode="numeric"
              autoComplete="postal-code"
              maxLength={9}
              value={f.postalCode}
              onChange={set("postalCode")}
            />
          </div>
          <div className="space-y-1">
            <Label htmlFor="pay-holder-number">{t("pay.holder_address_number", "Número")}</Label>
            <Input id="pay-holder-number" value={f.addressNumber} onChange={set("addressNumber")} />
          </div>
        </div>
      </fieldset>

      <Button type="submit" className="w-full" disabled={submitting}>
        {submitting ? t("pay.processing", "Processando...") : submitLabel}
      </Button>
    </form>
  );
}
