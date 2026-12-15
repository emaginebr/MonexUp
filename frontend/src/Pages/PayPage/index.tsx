import { useCallback, useEffect, useRef, useState } from "react";
import { useParams } from "react-router-dom";
import { useTranslation } from "react-i18next";
import { toast } from "sonner";
import { CheckCircle2, Clock, Ban, Undo2, ShieldAlert, CreditCard } from "lucide-react";

import { Alert, AlertDescription, AlertTitle } from "../../Components/ui/alert";
import { Badge } from "../../Components/ui/badge";
import { Button } from "../../Components/ui/button";
import { Card, CardContent } from "../../Components/ui/card";
import { Skeleton } from "../../Components/ui/skeleton";
import PayService from "../../Services/PayService";
import {
  CardData,
  CardHolderData,
  ChargeStatus,
  PayMethod,
  PublicCharge,
} from "../../types/payment";
import CardForm from "./CardForm";
import { BoletoPanel, PixPanel } from "./Panels";
import {
  FREQUENCY_LABELS,
  METHOD_LABELS,
  POLL_INTERVAL_MS,
  POLL_MAX_MS,
  errorMessageKey,
  formatDate,
  formatMoney,
} from "./payHelpers";

type LoadState = "loading" | "ready" | "not_found" | "error";

const FINAL_STATUSES: ChargeStatus[] = ["paid", "active", "canceled", "refunded"];
const PAID_STATUSES: ChargeStatus[] = ["paid", "active"];

/**
 * PayPage — public, anonymous checkout at `/pay/:code`. Talks only to the
 * MonexUp API. Card data stays in CardForm's local state.
 */
export default function PayPage() {
  const { code = "" } = useParams();
  const { t, i18n } = useTranslation();
  const locale = i18n.language || "pt";

  const [loadState, setLoadState] = useState<LoadState>("loading");
  const [charge, setCharge] = useState<PublicCharge | null>(null);
  const [selected, setSelected] = useState<PayMethod | null>(null);
  const [busy, setBusy] = useState<boolean>(false);
  const [changingCard, setChangingCard] = useState<boolean>(false);
  const [cardError, setCardError] = useState<string | null>(null);
  const pollStartedAt = useRef<number>(0);

  const load = useCallback(async () => {
    const ret = await PayService.getCharge(code);
    if (ret.ok && ret.data) {
      setCharge(ret.data);
      setLoadState("ready");
      return ret.data;
    }
    setLoadState(ret.httpStatus === 404 || ret.code === "not_found" ? "not_found" : "error");
    return null;
  }, [code]);

  useEffect(() => {
    setLoadState("loading");
    load();
  }, [load]);

  // Default / locked method selection.
  useEffect(() => {
    if (!charge) return;
    if (charge.lockedMethod) {
      setSelected(charge.lockedMethod);
    } else if (!selected || !charge.allowedMethods.includes(selected)) {
      setSelected(charge.current?.method ?? charge.allowedMethods[0] ?? null);
    }
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [charge]);

  const status = charge?.status;
  const currentPaymentId = charge?.current?.paymentId;
  const isPolling =
    !!charge &&
    charge.paymentsEnabled !== false &&
    !!status &&
    !FINAL_STATUSES.includes(status) &&
    !!charge.current &&
    charge.current.method !== "credit_card";

  // Polling: every 3 s, up to 30 min, stops when paid / terminal.
  useEffect(() => {
    if (!isPolling) return;
    pollStartedAt.current = Date.now();
    const id = window.setInterval(async () => {
      if (Date.now() - pollStartedAt.current > POLL_MAX_MS) {
        window.clearInterval(id);
        return;
      }
      const ret = await PayService.getStatus(code);
      if (ret.ok && ret.data && ret.data.status !== status) {
        window.clearInterval(id);
        await load();
      } else if (ret.ok && ret.data?.current && ret.data.current.status === "paid") {
        window.clearInterval(id);
        await load();
      }
    }, POLL_INTERVAL_MS);
    return () => window.clearInterval(id);
  }, [isPolling, code, status, currentPaymentId, load]);

  const checkout = async (method: "pix" | "boleto") => {
    setBusy(true);
    const ret = await PayService.checkout(code, { method });
    setBusy(false);
    if (ret.ok) {
      await load();
    } else {
      toast.error(t(errorMessageKey(ret.code), "Não foi possível processar o pagamento."));
      if (ret.code === "already_paid") await load();
    }
  };

  const payWithCard = async (card: CardData, holder: CardHolderData) => {
    setBusy(true);
    setCardError(null);
    const ret = await PayService.checkout(code, { method: "credit_card", creditCard: card, holder });
    setBusy(false);
    if (ret.ok) {
      await load();
    } else {
      const key = errorMessageKey(ret.code);
      setCardError(key);
      toast.error(t(key, "Não foi possível processar o pagamento."));
    }
  };

  const swapCard = async (card: CardData, holder: CardHolderData) => {
    setBusy(true);
    setCardError(null);
    const ret = await PayService.changeCard(code, card, holder);
    setBusy(false);
    if (ret.ok && ret.data) {
      toast.success(t("pay.card_changed", "Cartão atualizado."));
      setChangingCard(false);
      await load();
    } else {
      const key = errorMessageKey(ret.code);
      setCardError(key);
      toast.error(t(key, "Não foi possível atualizar o cartão."));
    }
  };

  const shell = (children: React.ReactNode) => (
    <main className="mnx-surface-light bg-mnx-neutral-50 min-h-screen px-4 py-8">
      <div className="mx-auto w-full max-w-lg">{children}</div>
    </main>
  );

  const notice = (icon: React.ReactNode, title: string, text?: string, variant: "info" | "success" | "warning" | "destructive" = "info") =>
    shell(
      <Card>
        <CardContent className="space-y-3 pt-6 text-center">
          <div className="mx-auto flex h-12 w-12 items-center justify-center" aria-hidden="true">{icon}</div>
          <Alert variant={variant}>
            <AlertTitle>{title}</AlertTitle>
            {text && <AlertDescription>{text}</AlertDescription>}
          </Alert>
        </CardContent>
      </Card>
    );

  if (loadState === "loading") {
    return shell(
      <Card>
        <CardContent className="space-y-4 pt-6" aria-busy="true">
          <Skeleton className="h-6 w-2/3" />
          <Skeleton className="h-10 w-1/2" />
          <Skeleton className="h-40 w-full" />
        </CardContent>
      </Card>
    );
  }
  if (loadState === "not_found") {
    return notice(<ShieldAlert />, t("pay.errors.not_found", "Cobrança não encontrada."), undefined, "warning");
  }
  if (loadState === "error" || !charge) {
    return notice(
      <ShieldAlert />,
      t("pay.errors.generic", "Não foi possível carregar a cobrança. Tente novamente."),
      undefined,
      "destructive"
    );
  }
  if (charge.paymentsEnabled === false) {
    return notice(<ShieldAlert />, t("pay.errors.payments_unavailable", "Pagamentos indisponíveis no momento."), undefined, "warning");
  }

  const recurring = charge.frequency > 0;
  const freq = FREQUENCY_LABELS[charge.frequency];
  const methods = charge.lockedMethod ? [charge.lockedMethod] : charge.allowedMethods;
  const current = charge.current ?? null;

  // Product block (spec 022); legacy charges have no productName and keep the plain layout.
  const hasProduct = !!charge.productName;
  const hasBreakdown = hasProduct && charge.productAmount != null && charge.deliveryAmount != null;

  const summary = (
    <section className="space-y-1 border-b pb-4" aria-label={t("pay.summary", "Resumo da cobrança")}>
      <p className="text-xs uppercase tracking-wide text-graphite-500">
        {charge.networkName} · {charge.sellerName}
      </p>
      {hasProduct ? (
        <div className="space-y-3 py-2">
          {charge.productImageUrl && (
            <img
              src={charge.productImageUrl}
              alt={charge.productName ?? ""}
              className="max-h-56 w-full rounded-md object-cover"
            />
          )}
          <div className="flex flex-wrap items-center gap-2">
            <h1 className="font-display text-xl font-semibold">{charge.productName}</h1>
            {charge.isDonation && <Badge variant="soft">{t("pay.donation", "Doação")}</Badge>}
          </div>
          {charge.productDescription && (
            <p className="whitespace-pre-line text-sm text-graphite-600">{charge.productDescription}</p>
          )}
          {hasBreakdown && (
            <dl className="space-y-1 text-sm">
              <div className="flex justify-between">
                <dt className="text-graphite-500">{t("pay.product_amount", "Produto")}</dt>
                <dd>{formatMoney(charge.productAmount ?? 0, locale)}</dd>
              </div>
              <div className="flex justify-between">
                <dt className="text-graphite-500">{t("pay.delivery_amount", "Entrega")}</dt>
                <dd>{formatMoney(charge.deliveryAmount ?? 0, locale)}</dd>
              </div>
            </dl>
          )}
        </div>
      ) : (
        <h1 className="font-display text-xl font-semibold">{charge.description}</h1>
      )}
      <p className="font-display text-3xl font-bold">{formatMoney(charge.amount, locale)}</p>
      <p className="text-sm text-graphite-500">
        {freq ? t(freq[0], freq[1]) : ""} · {charge.customerName}
      </p>
    </section>
  );

  // Terminal / informative states.
  if (PAID_STATUSES.includes(charge.status)) {
    const isActive = charge.status === "active";
    return shell(
      <Card>
        <CardContent className="space-y-4 pt-6">
          {summary}
          <Alert variant="success">
            <div className="flex items-center gap-2">
              <CheckCircle2 size={20} aria-hidden="true" />
              <AlertTitle className="mb-0">
                {isActive
                  ? t("pay.status_active", "Assinatura ativa")
                  : t("pay.status_paid", "Pagamento confirmado")}
              </AlertTitle>
            </div>
            <AlertDescription className="mt-2">
              {t("pay.status_paid_hint", "Obrigado! Você receberá a confirmação por email.")}
            </AlertDescription>
          </Alert>
          {recurring && charge.nextDueDate && (
            <p className="text-sm">
              {t("pay.next_due", "Próxima cobrança")}: <strong>{formatDate(charge.nextDueDate, locale)}</strong>
            </p>
          )}
          {recurring && charge.card && renderSavedCard()}
        </CardContent>
      </Card>
    );
  }
  if (charge.status === "canceled") {
    return notice(<Ban />, t("pay.status_canceled", "Esta cobrança foi cancelada."), undefined, "warning");
  }
  if (charge.status === "refunded") {
    return notice(<Undo2 />, t("pay.status_refunded", "Este pagamento foi estornado."), undefined, "info");
  }
  if (charge.status === "under_review") {
    return notice(
      <Clock />,
      t("pay.status_under_review", "Pagamento em análise"),
      t("pay.status_under_review_hint", "Estamos analisando o pagamento. Você será avisado por email."),
      "info"
    );
  }

  function renderSavedCard() {
    if (!charge?.card) return null;
    return (
      <div className="space-y-3 rounded-lg border p-4">
        <div className="flex items-center gap-2 text-sm">
          <CreditCard size={18} aria-hidden="true" />
          <span>
            {charge.card.brand} •••• {charge.card.last4}
          </span>
        </div>
        {!changingCard ? (
          <Button type="button" variant="outline" onClick={() => setChangingCard(true)}>
            {t("pay.change_card", "Trocar cartão")}
          </Button>
        ) : (
          <div className="space-y-3">
            {cardError && (
              <Alert variant="destructive">
                <AlertDescription>{t(cardError, "Não foi possível atualizar o cartão.")}</AlertDescription>
              </Alert>
            )}
            <CardForm
              submitLabel={t("pay.save_card", "Salvar novo cartão")}
              submitting={busy}
              onSubmit={swapCard}
              onInvalid={() => toast.error(t("pay.errors.invalid_request", "Dados inválidos. Confira os campos."))}
            />
            <Button type="button" variant="link" onClick={() => setChangingCard(false)} disabled={busy}>
              {t("pay.cancel", "Cancelar")}
            </Button>
          </div>
        )}
      </div>
    );
  }

  const renderMethod = () => {
    if (!selected) return null;
    if (selected === "pix") {
      if (current?.method === "pix" && current.pix) return <PixPanel pix={current.pix} locale={locale} />;
      return (
        <Button type="button" className="w-full" disabled={busy} onClick={() => checkout("pix")}>
          {busy ? t("pay.processing", "Processando...") : t("pay.generate_pix", "Gerar PIX")}
        </Button>
      );
    }
    if (selected === "boleto") {
      if (current?.method === "boleto" && current.boleto) {
        return (
          <BoletoPanel
            boleto={current.boleto}
            pdfUrl={PayService.boletoPdfUrl(code, current.paymentId)}
            dueDate={current.dueDate}
            locale={locale}
          />
        );
      }
      return (
        <Button type="button" className="w-full" disabled={busy} onClick={() => checkout("boleto")}>
          {busy ? t("pay.processing", "Processando...") : t("pay.generate_boleto", "Gerar boleto")}
        </Button>
      );
    }
    // credit_card
    if (recurring && charge.card) {
      return (
        <div className="space-y-3">
          <p className="text-sm text-graphite-500">
            {t("pay.card_saved_hint", "As próximas cobranças serão feitas neste cartão.")}
          </p>
          {charge.nextDueDate && (
            <p className="text-sm">
              {t("pay.next_due", "Próxima cobrança")}: <strong>{formatDate(charge.nextDueDate, locale)}</strong>
            </p>
          )}
          {renderSavedCard()}
        </div>
      );
    }
    return (
      <div className="space-y-3">
        {cardError && (
          <Alert variant="destructive">
            <AlertDescription>{t(cardError, "Não foi possível processar o pagamento.")}</AlertDescription>
          </Alert>
        )}
        <CardForm
          submitLabel={t("pay.pay_amount", "Pagar {{amount}}", { amount: formatMoney(charge.amount, locale) })}
          submitting={busy}
          onSubmit={payWithCard}
          onInvalid={() => toast.error(t("pay.errors.invalid_request", "Dados inválidos. Confira os campos."))}
        />
      </div>
    );
  };

  return shell(
    <Card>
      <CardContent className="space-y-5 pt-6">
        {summary}
        {recurring && charge.lockedMethod && (
          <p className="text-xs text-graphite-500">
            {t("pay.method_locked_hint", "Esta cobrança recorrente usa uma única forma de pagamento.")}
          </p>
        )}
        {methods.length === 0 ? (
          <Alert variant="warning">
            <AlertTitle>{t("pay.errors.payments_unavailable", "Pagamentos indisponíveis no momento.")}</AlertTitle>
          </Alert>
        ) : (
          <>
            <div role="tablist" aria-label={t("pay.choose_method", "Forma de pagamento")} className="flex gap-1 rounded-lg bg-muted p-1">
              {methods.map((m) => (
                <button
                  key={m}
                  type="button"
                  role="tab"
                  id={`pay-tab-${m}`}
                  aria-selected={selected === m}
                  aria-controls="pay-tabpanel"
                  disabled={busy}
                  onClick={() => {
                    setSelected(m);
                    setCardError(null);
                  }}
                  className={
                    "flex-1 rounded-md px-3 py-2 text-sm font-medium transition-colors " +
                    (selected === m ? "bg-background shadow-sm" : "text-graphite-500 hover:text-foreground")
                  }
                >
                  {t(METHOD_LABELS[m][0], METHOD_LABELS[m][1])}
                </button>
              ))}
            </div>
            <div id="pay-tabpanel" role="tabpanel" aria-labelledby={selected ? `pay-tab-${selected}` : undefined}>
              {renderMethod()}
            </div>
          </>
        )}
      </CardContent>
    </Card>
  );
}
