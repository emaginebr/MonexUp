import { ReactNode, useContext, useEffect, useMemo, useState } from "react";
import { Link, useNavigate, useParams } from "react-router-dom";
import { useTranslation } from "react-i18next";
import { ArrowLeft, Copy, Mail, XCircle } from "lucide-react";

import AuthContext from "../../Contexts/Auth/AuthContext";
import NetworkContext from "../../Contexts/Network/NetworkContext";
import OrderContext from "../../Contexts/Order/OrderContext";
import { Skeleton } from "../../Components/ui/skeleton";
import { UserRoleEnum } from "../../DTO/Enum/UserRoleEnum";
import { PaymentInfo, orderStatusFromCode } from "../../types/payment";
import { useChargeActions } from "../BillingManagePage/useChargeActions";
import { FREQUENCY_LABELS } from "../PayPage/payHelpers";
import {
  formatDateShort,
  formatDateTimeShort,
  formatPrice,
  installmentStatusPill,
  orderStatusPill,
  paymentMethodLabel,
} from "../InvoiceDetailPage/invoiceHelpers";

/**
 * OrderDetailPage — `/admin/orders/:orderId`. Shows a charge (order) and its
 * payments. Visibility per role is enforced by the API; the page only gates
 * roles that can never see charges.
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

export default function OrderDetailPage() {
  const { t } = useTranslation();
  const navigate = useNavigate();
  const authContext = useContext(AuthContext);
  const networkContext = useContext(NetworkContext);
  const orderContext = useContext(OrderContext);

  const { orderId: orderIdStr } = useParams<{ orderId: string }>();
  const orderId = Number(orderIdStr);
  const [pageState, setPageState] = useState<PageState>("loading");

  const currentRole = networkContext.currentRole;
  const roleAllowed = useMemo(
    () =>
      currentRole === UserRoleEnum.NetworkManager ||
      currentRole === UserRoleEnum.Administrator ||
      currentRole === UserRoleEnum.Seller ||
      currentRole === UserRoleEnum.User,
    [currentRole]
  );
  void authContext;

  const load = () => {
    if (!orderId || Number.isNaN(orderId)) {
      setPageState("not_found");
      return;
    }
    if (!roleAllowed) {
      setPageState("not_authorized");
      return;
    }
    setPageState("loading");
    orderContext.getById(orderId).then((ret) => {
      if (!ret.sucesso) setPageState("error");
      else if (!ret.order) setPageState("not_found");
      else setPageState("ready");
    });
  };

  useEffect(() => {
    load();
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [orderId, roleAllowed]);

  const actions = useChargeActions(load);
  const order = orderContext.order;
  const pill = order ? orderStatusPill(order.status, t) : null;
  const orderStatus = order ? orderStatusFromCode(order.status) : null;
  const canAct = order && orderStatus !== "canceled" && orderStatus !== "refunded";
  const payments: PaymentInfo[] = order?.payments ?? [];
  const freq = order ? FREQUENCY_LABELS[order.frequency] : null;

  return (
    <main className="mnx-surface-light bg-mnx-neutral-50 min-h-screen">
      {actions.modal}
      <div className="max-w-container mx-auto px-shell pt-6 pb-12">
        <section className="flex items-center justify-between gap-4 mb-6 animate-fade-up">
          <h1 className="font-display text-2xl font-bold tracking-tight text-graphite-900">
            {t("charge.title", { orderId })}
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
              <Skeleton className="h-4 w-2/3" />
            </div>
          )}

          {pageState === "not_authorized" && (
            <p className="text-sm text-graphite-700">{t("charge.not_authorized", "Você não tem acesso a esta cobrança.")}</p>
          )}
          {pageState === "not_found" && (
            <p className="text-sm text-graphite-700">{t("charge.not_found", "Cobrança não encontrada.")}</p>
          )}
          {pageState === "error" && (
            <p className="text-sm text-rose-700">{t("charge.load_error", "Não foi possível carregar a cobrança.")}</p>
          )}

          {pageState === "ready" && order && pill && (
            <div className="space-y-6">
              <div className="flex flex-wrap items-center gap-3">
                <span className={pill.className}>{pill.label}</span>
                <span className="text-lg font-semibold text-graphite-900 mnx-num tabular-nums">
                  R$ {formatPrice(order.amount)}
                </span>
                {freq && <span className="text-sm text-graphite-500">{t(freq[0], freq[1])}</span>}
              </div>

              <dl className="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-3 gap-4">
                <Field label={t("billing_item_description", "Descrição")}>
                  {order.productName
                    ? order.productCode
                      ? `${order.productCode} - ${order.productName}`
                      : order.productName
                    : order.description}
                </Field>
                <Field label={t("billing_customer_name", "Cliente")}>{order.customerName}</Field>
                <Field label={t("billing_customer_email", "Email")}>{order.customerEmail}</Field>
                <Field label={t("billing_customer_document", "CPF/CNPJ")}>
                  {order.customerDocumentMasked || "—"}
                </Field>
                <Field label={t("billingPage.col_seller", "Vendedor")}>{order.sellerName || "—"}</Field>
                <Field label={t("charge.label_method", "Forma de pagamento")}>
                  {paymentMethodLabel(order.paymentMethod, t)}
                  {order.card ? ` · ${order.card.brand} •••• ${order.card.last4}` : ""}
                </Field>
                <Field label={t("billing_next_charge", "Próxima cobrança")}>{formatDateShort(order.nextDueDate)}</Field>
                <Field label={t("charge.label_created_at", "Criada em")}>{formatDateTimeShort(order.createdAt)}</Field>
              </dl>

              {order.payUrl && (
                <div className="flex flex-wrap items-center gap-2 rounded-lg border border-mnx-neutral-200 bg-white p-3">
                  <code className="flex-1 min-w-0 truncate text-xs text-graphite-700">{order.payUrl}</code>
                  <button
                    type="button"
                    onClick={() => actions.copyLink(order.payUrl)}
                    className="inline-flex h-8 items-center gap-1.5 px-3 rounded-md text-xs font-medium text-graphite-700 hover:bg-mnx-neutral-100"
                  >
                    <Copy size={14} aria-hidden="true" />
                    {t("billing_copy_link", "Copiar link")}
                  </button>
                  {canAct && (
                    <button
                      type="button"
                      onClick={() => actions.resend(order.orderId)}
                      className="inline-flex h-8 items-center gap-1.5 px-3 rounded-md text-xs font-medium text-graphite-700 hover:bg-mnx-neutral-100"
                    >
                      <Mail size={14} aria-hidden="true" />
                      {t("billing_resend_link", "Reenviar link")}
                    </button>
                  )}
                  {canAct && (
                    <button
                      type="button"
                      onClick={() => actions.requestCancel(order.orderId)}
                      className="inline-flex h-8 items-center gap-1.5 px-3 rounded-md text-xs font-medium text-rose-700 hover:bg-rose-500/10"
                    >
                      <XCircle size={14} aria-hidden="true" />
                      {t("billing_cancel_charge", "Cancelar cobrança")}
                    </button>
                  )}
                </div>
              )}

              <div>
                <h2 className="font-display text-base font-semibold text-graphite-900 mb-2">
                  {t("charge.section_payments", "Pagamentos")}
                </h2>
                {payments.length === 0 ? (
                  <p className="text-sm text-graphite-500">{t("charge.no_payments", "Nenhum pagamento registrado.")}</p>
                ) : (
                  <div className="rounded-xl border border-mnx-neutral-200 overflow-hidden bg-white divide-y divide-mnx-neutral-100">
                    {payments.map((p) => {
                      const pp = installmentStatusPill(p.status, t);
                      return (
                        <div key={p.paymentId} className="flex flex-wrap items-center gap-x-4 gap-y-1 px-4 py-3">
                          <Link
                            to={`/admin/orders/${order.orderId}/invoices/${p.paymentId}`}
                            className="text-sm font-semibold text-graphite-900 hover:text-orange-700 mnx-num"
                          >
                            #{p.paymentId}
                          </Link>
                          <span className="text-sm text-graphite-700">{paymentMethodLabel(p.method, t)}</span>
                          <span className="text-sm text-graphite-500">{formatDateShort(p.dueDate)}</span>
                          <span className="ml-auto text-sm font-semibold mnx-num tabular-nums">R$ {formatPrice(p.amount)}</span>
                          <span className={pp.className}>{pp.label}</span>
                        </div>
                      );
                    })}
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
