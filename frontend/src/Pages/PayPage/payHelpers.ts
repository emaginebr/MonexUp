import { ChargeFrequency, PayMethod } from "../../types/payment";

/** Error `code` (contract table) -> i18n key. Unknown/missing codes fall back to a generic message. */
const ERROR_KEYS: Record<string, string> = {
  invalid_request: "pay.errors.invalid_request",
  card_refused: "pay.errors.card_refused",
  forbidden: "pay.errors.forbidden",
  not_found: "pay.errors.not_found",
  already_paid: "pay.errors.already_paid",
  method_locked: "pay.errors.method_locked",
  too_many_requests: "pay.errors.too_many_requests",
  payment_provider_error: "pay.errors.payment_provider_error",
  payments_unavailable: "pay.errors.payments_unavailable",
};

export function errorMessageKey(code?: string): string {
  return (code && ERROR_KEYS[code]) || "pay.errors.generic";
}

export const POLL_INTERVAL_MS = 3000;
export const POLL_MAX_MS = 30 * 60 * 1000;

export const METHOD_LABELS: Record<PayMethod, [string, string]> = {
  pix: ["pay.method_pix", "PIX"],
  boleto: ["pay.method_boleto", "Boleto"],
  credit_card: ["pay.method_card", "Cartão"],
};

export const FREQUENCY_LABELS: Record<ChargeFrequency, [string, string]> = {
  0: ["pay.freq_once", "Pagamento único"],
  1: ["pay.freq_monthly", "Mensal"],
  2: ["pay.freq_bimonthly", "Bimestral"],
  3: ["pay.freq_quarterly", "Trimestral"],
  6: ["pay.freq_semiannual", "Semestral"],
  12: ["pay.freq_annual", "Anual"],
};

export function formatMoney(value: number, locale: string): string {
  return new Intl.NumberFormat(locale, { style: "currency", currency: "BRL" }).format(value);
}

export function formatDate(value: string | null | undefined, locale: string, withTime = false): string {
  if (!value) return "";
  const d = new Date(value.length === 10 ? `${value}T12:00:00` : value);
  if (isNaN(d.getTime())) return "";
  return new Intl.DateTimeFormat(
    locale,
    withTime ? { dateStyle: "short", timeStyle: "short" } : { dateStyle: "medium" }
  ).format(d);
}

export async function copyText(text: string): Promise<boolean> {
  try {
    await navigator.clipboard.writeText(text);
    return true;
  } catch {
    // Clipboard API unavailable (insecure context / denied): legacy fallback.
    try {
      const el = document.createElement("textarea");
      el.value = text;
      el.setAttribute("readonly", "");
      el.style.position = "fixed";
      el.style.opacity = "0";
      document.body.appendChild(el);
      el.select();
      const ok = document.execCommand("copy");
      document.body.removeChild(el);
      return ok;
    } catch (err) {
      console.warn("copy failed", err instanceof Error ? err.name : "unknown");
      return false;
    }
  }
}

export function onlyDigits(value: string): string {
  return value.replace(/\D/g, "");
}

/** Strips spaces and splits "MM/YY" or "MM/YYYY" into the API's month / 4-digit year. */
export function parseExpiry(value: string): { month: string; year: string } | null {
  const m = value.trim().match(/^(\d{2})\s*\/\s*(\d{2}|\d{4})$/);
  if (!m) return null;
  const month = parseInt(m[1], 10);
  if (month < 1 || month > 12) return null;
  const year = m[2].length === 2 ? `20${m[2]}` : m[2];
  return { month: m[1], year };
}
