import {
  ChargeStatus,
  PayMethod,
  orderStatusFromCode,
  paymentMethodFromCode,
  paymentStatusFromCode,
} from "../../types/payment";

/**
 * invoiceHelpers — shared formatting + status utilities for the billing /
 * order / payment detail pages. The authenticated routes send numeric enums;
 * use `installmentStatusPill` / `orderStatusPill` for those. `paymentStatusPill`
 * takes the text form (`ChargeStatus`).
 */

export function formatPrice(value: number | null | undefined): string {
  const n = typeof value === "number" && Number.isFinite(value) ? value : 0;
  return n.toLocaleString("pt-BR", {
    minimumFractionDigits: 2,
    maximumFractionDigits: 2,
  });
}

/** Rejects empty values and the .NET DateTime.MinValue placeholder. */
export function isValidDate(iso?: string | null): boolean {
  if (!iso) return false;
  if (iso.startsWith("0001-01-01")) return false;
  return !Number.isNaN(new Date(iso).getTime());
}

const pad = (n: number) => String(n).padStart(2, "0");

export function formatDateShort(iso?: string | null): string {
  if (!isValidDate(iso)) return "—";
  const d = new Date(iso as string);
  return `${pad(d.getDate())}/${pad(d.getMonth() + 1)}/${d.getFullYear()}`;
}

export function formatDateTimeShort(iso?: string | null): string {
  if (!isValidDate(iso)) return "—";
  const d = new Date(iso as string);
  return `${formatDateShort(iso)} ${pad(d.getHours())}:${pad(d.getMinutes())}`;
}

export interface StatusPill {
  label: string;
  className: string;
}

const PILL_BASE = "inline-flex items-center gap-1 rounded-full px-2 py-0.5 text-[11px] font-semibold ring-1 ring-inset";

export function paymentStatusPill(status: ChargeStatus | string | undefined, t: any): StatusPill {
  switch (status) {
    case "paid":
      return { label: t("paymentStatus.paid", "Pago"), className: `${PILL_BASE} bg-emerald-500/10 text-emerald-700 ring-emerald-500/20` };
    case "active":
      return { label: t("paymentStatus.active", "Ativa"), className: `${PILL_BASE} bg-emerald-500/10 text-emerald-700 ring-emerald-500/20` };
    case "overdue":
      return { label: t("paymentStatus.overdue", "Vencida"), className: `${PILL_BASE} bg-rose-500/10 text-rose-700 ring-rose-500/20` };
    case "canceled":
      return { label: t("paymentStatus.canceled", "Cancelada"), className: `${PILL_BASE} bg-slate-500/10 text-slate-600 ring-slate-500/20` };
    case "refunded":
      return { label: t("paymentStatus.refunded", "Estornada"), className: `${PILL_BASE} bg-slate-500/10 text-slate-600 ring-slate-500/20` };
    case "under_review":
      return { label: t("paymentStatus.under_review", "Em análise"), className: `${PILL_BASE} bg-violet-500/10 text-violet-700 ring-violet-500/20` };
    case "refused":
      return { label: t("paymentStatus.refused", "Recusada"), className: `${PILL_BASE} bg-rose-500/10 text-rose-700 ring-rose-500/20` };
    case "pending":
    default:
      return { label: t("paymentStatus.pending", "Pendente"), className: `${PILL_BASE} bg-amber-500/10 text-amber-700 ring-amber-500/20` };
  }
}

/** Pill for an installment: `status` is the numeric PaymentStatusEnum (or text). */
export function installmentStatusPill(status: number | string | undefined, t: any): StatusPill {
  return paymentStatusPill(paymentStatusFromCode(status), t);
}

/** Pill for an order: `status` is the numeric OrderStatusEnum (or text). */
export function orderStatusPill(status: number | string | undefined, t: any): StatusPill {
  return paymentStatusPill(orderStatusFromCode(status), t);
}

/** Label for a method: numeric PaymentMethodEnum (authenticated routes) or text (/pay). */
export function paymentMethodLabel(methodValue: PayMethod | number | string | null | undefined, t: any): string {
  const method = paymentMethodFromCode(methodValue);
  switch (method) {
    case "pix":
      return t("pay.method_pix", "PIX");
    case "boleto":
      return t("pay.method_boleto", "Boleto");
    case "credit_card":
      return t("pay.method_card", "Cartão");
    default:
      return "—";
  }
}
