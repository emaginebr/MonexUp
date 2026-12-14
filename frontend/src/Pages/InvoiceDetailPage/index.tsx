import { ReactNode, useContext, useEffect, useMemo, useState } from "react";
import { useNavigate, useParams } from "react-router-dom";
import { useTranslation } from "react-i18next";
import { ArrowLeft } from "lucide-react";

import NetworkContext from "../../Contexts/Network/NetworkContext";
import OrderContext from "../../Contexts/Order/OrderContext";
import { Skeleton } from "../../Components/ui/skeleton";
import { UserRoleEnum } from "../../DTO/Enum/UserRoleEnum";
import InvoiceInfo from "../../DTO/Domain/InvoiceInfo";
import {
  formatDateShort,
  formatDateTimeShort,
  formatPrice,
  installmentStatusPill,
  paymentMethodLabel,
} from "./invoiceHelpers";

/**
 * InvoiceDetailPage — `/admin/orders/:orderId/invoices/:invoiceId`.
 * Read-only render of one payment of a charge plus the commissions it generated.
 */

type PageState = "loading" | "ready" | "error" | "not_found" | "not_authorized";

function Field({ label, children }: { label: string; children: ReactNode }) {
  return (
    <div className="min-w-0">
      <dt className="text-[0.65rem] uppercase tracking-wider font-semibold text-graphite-400">{label}</dt>
      <dd className="mt-0.5 text-sm text-graphite-900 break-words">{children}</dd>
    </div>
  );
}

export default function InvoiceDetailPage() {
  const { t } = useTranslation();
  const navigate = useNavigate();
  const networkContext = useContext(NetworkContext);
  const orderContext = useContext(OrderContext);

  const { orderId: orderIdStr, invoiceId: invoiceIdStr } = useParams<{ orderId: string; invoiceId: string }>();
  const orderId = Number(orderIdStr);
  const paymentId = Number(invoiceIdStr);

  const [pageState, setPageState] = useState<PageState>("loading");
  const [payment, setPayment] = useState<InvoiceInfo | null>(null);

  const currentRole = networkContext.currentRole;
  const roleAllowed = useMemo(
    () =>
      currentRole === UserRoleEnum.NetworkManager ||
      currentRole === UserRoleEnum.Administrator ||
      currentRole === UserRoleEnum.Seller ||
      currentRole === UserRoleEnum.User,
    [currentRole]
  );

  useEffect(() => {
    if (!orderId || Number.isNaN(orderId) || !paymentId || Number.isNaN(paymentId)) {
      setPageState("not_found");
      return;
    }
    if (!roleAllowed) {
      setPageState("not_authorized");
      return;
    }
    setPageState("loading");
    orderContext.getInvoice(orderId, paymentId).then((ret) => {
      if (!ret.sucesso) {
        setPageState("error");
        return;
      }
      const loaded = ret.invoice as InvoiceInfo | null;
      if (!loaded) {
        setPageState("not_found");
        return;
      }
      setPayment(loaded);
      setPageState("ready");
    });
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [orderId, paymentId, roleAllowed]);

  const pill = payment ? installmentStatusPill(payment.status, t) : null;
  const fees = payment?.fees ?? [];

  return (
    <main className="mnx-surface-light bg-mnx-neutral-50 min-h-screen">
      <div className="max-w-container mx-auto px-shell pt-6 pb-12">
        <section className="flex items-center justify-between gap-4 mb-6 animate-fade-up">
          <h1 className="font-display text-2xl font-bold tracking-tight text-graphite-900">
            {t("charge.payment_title", { paymentId })}
          </h1>
          <button
            type="button"
            onClick={() => navigate(-1)}
            className="inline-flex h-9 items-center gap-2 px-3 rounded-md text-sm font-medium text-graphite-700 hover:bg-mnx-neutral-100"
          >
            <ArrowLeft size={16} aria-hidden="true" />
            {t("charge.back", "Voltar")}
          </button>
        </section>

        <section className="auth-card relative p-4 sm:p-6 animate-fade-up">
          {pageState === "loading" && (
            <div aria-busy="true" className="space-y-3">
              <Skeleton className="h-5 w-1/3" />
              <Skeleton className="h-4 w-1/2" />
            </div>
          )}
          {pageState === "not_authorized" && (
            <p className="text-sm text-graphite-700">{t("charge.not_authorized", "Você não tem acesso a esta cobrança.")}</p>
          )}
          {pageState === "not_found" && (
            <p className="text-sm text-graphite-700">{t("charge.payment_not_found", "Pagamento não encontrado.")}</p>
          )}
          {pageState === "error" && (
            <p className="text-sm text-rose-700">{t("charge.payment_load_error", "Não foi possível carregar o pagamento.")}</p>
          )}

          {pageState === "ready" && payment && pill && (
            <div className="space-y-6">
              <div className="flex flex-wrap items-center gap-3">
                <span className={pill.className}>{pill.label}</span>
                <span className="text-lg font-semibold text-graphite-900 mnx-num tabular-nums">
                  R$ {formatPrice(payment.amount)}
                </span>
              </div>

              <dl className="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-3 gap-4">
                <Field label={t("charge.label_method", "Forma de pagamento")}>
                  {paymentMethodLabel(payment.method, t)}
                  {payment.card ? ` · ${payment.card.brand} •••• ${payment.card.last4}` : ""}
                </Field>
                <Field label={t("charge.due_date", "Vencimento")}>{formatDateShort(payment.dueDate)}</Field>
                <Field label={t("charge.paid_at", "Pago em")}>{formatDateTimeShort(payment.paidAt)}</Field>
                <Field label={t("charge.paid_amount", "Valor pago")}>
                  {payment.paidAmount != null ? `R$ ${formatPrice(payment.paidAmount)}` : "—"}
                </Field>
              </dl>

              <div>
                <h2 className="font-display text-base font-semibold text-graphite-900 mb-2">
                  {t("charge.section_fees", "Comissões")}
                </h2>
                {fees.length === 0 ? (
                  <p className="text-sm text-graphite-500">{t("charge.no_fees", "Nenhuma comissão gerada.")}</p>
                ) : (
                  <div className="rounded-xl border border-mnx-neutral-200 overflow-hidden bg-white divide-y divide-mnx-neutral-100">
                    {fees.map((f) => (
                      <div key={f.feeId} className="flex flex-wrap items-center gap-x-4 px-4 py-3 text-sm">
                        <span className="text-graphite-500">{formatDateShort(f.paidAt)}</span>
                        <span className="text-graphite-500">
                          {t("charge.fee_release", "Liberação")}: {formatDateShort(f.withdrawalDueDate)}
                        </span>
                        <span className="ml-auto font-semibold mnx-num tabular-nums">R$ {formatPrice(f.amount)}</span>
                      </div>
                    ))}
                  </div>
                )}
              </div>
            </div>
          )}
        </section>
      </div>
    </main>
  );
}
