/**
 * Payment contract types (specs/021 contracts/api.md).
 * The frontend only talks to the MonexUp API; nothing here identifies the
 * underlying payment provider.
 */

export type PayMethod = "pix" | "boleto" | "credit_card";

/**
 * Text status used by the public `/pay` routes (and as the UI-normalized form
 * of the numeric codes sent by the authenticated routes). Order statuses use
 * pending/paid/active/overdue/under_review/refunded/canceled; payment
 * (installment) statuses use pending/paid/overdue/refused/canceled/refunded/under_review.
 */
export type ChargeStatus =
  | "pending"
  | "paid"
  | "active"
  | "overdue"
  | "refused"
  | "canceled"
  | "refunded"
  | "under_review";

/**
 * Numeric codes serialized by the authenticated routes (Order/*, Billing/*):
 * the backend has no string enum converter, so these arrive as numbers.
 * Exact values of C# PaymentMethodEnum / PaymentStatusEnum / OrderStatusEnum.
 */
export type PaymentMethodCode = 1 | 2 | 3;
export type PaymentStatusCode = 1 | 2 | 3 | 4 | 5 | 6 | 7;
export type OrderStatusCode = 1 | 2 | 3 | 4 | 5 | 6 | 7;

const PAYMENT_METHOD_BY_CODE: Record<number, PayMethod> = {
  1: "pix",
  2: "boleto",
  3: "credit_card",
};

const PAYMENT_STATUS_BY_CODE: Record<number, ChargeStatus> = {
  1: "pending",
  2: "paid",
  3: "overdue",
  4: "refused",
  5: "canceled",
  6: "refunded",
  7: "under_review",
};

const ORDER_STATUS_BY_CODE: Record<number, ChargeStatus> = {
  1: "pending",
  2: "paid",
  3: "active",
  4: "overdue",
  5: "under_review",
  6: "refunded",
  7: "canceled",
};

/** Numeric method code (authenticated routes) or text (public routes) -> text. */
export function paymentMethodFromCode(value: number | string | null | undefined): PayMethod | null {
  if (typeof value === "number") return PAYMENT_METHOD_BY_CODE[value] ?? null;
  if (value === "pix" || value === "boleto" || value === "credit_card") return value;
  return null;
}

/** Numeric payment (installment) status code, or text -> text. */
export function paymentStatusFromCode(value: number | string | null | undefined): ChargeStatus {
  if (typeof value === "number") return PAYMENT_STATUS_BY_CODE[value] ?? "pending";
  return (value as ChargeStatus) || "pending";
}

/** Numeric order status code, or text -> text. */
export function orderStatusFromCode(value: number | string | null | undefined): ChargeStatus {
  if (typeof value === "number") return ORDER_STATUS_BY_CODE[value] ?? "pending";
  return (value as ChargeStatus) || "pending";
}

/** 0 = one-off, otherwise the number of months between charges. */
export type ChargeFrequency = 0 | 1 | 2 | 3 | 6 | 12;

export const CHARGE_FREQUENCIES: ChargeFrequency[] = [0, 1, 2, 3, 6, 12];
export const MIN_CHARGE_AMOUNT = 5;

export interface CardSummary {
  brand: string;
  last4: string;
}

/** Error body returned by the new endpoints: `{ code, message }`. */
export interface PayError {
  code: string;
  message?: string;
}

// ---------------------------------------------------------------- Admin

export interface ChargeCreateRequest {
  networkId: number;
  customerName: string;
  customerEmail: string;
  customerDocument: string;
  customerPhone?: string;
  /** Required: an active product of the network (spec 022). Frequency, description and delivery come from it. */
  productId: number;
  /** Only for free-price products: value WITHOUT delivery. Omitted for fixed price. */
  amount?: number;
  /** yyyy-MM-dd, only meaningful when the product is recurring. */
  startDate?: string;
}

export interface ChargeCreateResponse {
  orderId: number;
  publicCode: string;
  payUrl: string;
}

export interface ChargeCancelResponse {
  status: ChargeStatus;
}

/** Installment as sent by Order/* and Billing/* (numeric enums). */
export interface PaymentInfo {
  paymentId: number;
  /** PaymentMethodEnum: 1 PIX, 2 boleto, 3 card. */
  method: PaymentMethodCode;
  amount: number;
  paidAmount?: number | null;
  dueDate?: string | null;
  /** PaymentStatusEnum (see paymentStatusFromCode). */
  status: PaymentStatusCode;
  paidAt?: string | null;
  card?: CardSummary | null;
}

export interface OrderPaymentInfo {
  orderId: number;
  networkId: number;
  sellerId?: number | null;
  sellerName?: string | null;
  customerName: string;
  customerEmail: string;
  /** Already masked by the API. */
  customerDocumentMasked?: string | null;
  description: string;
  amount: number;
  /** ChargeFrequencyEnum, numeric (0 one-off, 1, 2, 3, 6, 12). */
  frequency: ChargeFrequency;
  /** Product copy (spec 022); null/absent on legacy charges. */
  productId?: number | null;
  productCode?: string | null;
  productName?: string | null;
  deliveryAmount?: number | null;
  isDonation?: boolean | null;
  startDate?: string | null;
  /** OrderStatusEnum (see orderStatusFromCode). */
  status: OrderStatusCode;
  /** PaymentMethodEnum, null until a method is chosen. */
  paymentMethod?: PaymentMethodCode | null;
  card?: CardSummary | null;
  payUrl: string;
  createdAt: string;
  nextDueDate?: string | null;
  /** Only present on getById. */
  payments?: PaymentInfo[];
}

// --------------------------------------------------------------- Public

export interface PixData {
  /** data URI of the QR code image. */
  qrCodeImage: string;
  copyPaste: string;
  expiresAt?: string | null;
}

export interface BoletoData {
  /** Digitable line. */
  line: string;
  /** Same-origin API route that streams the PDF. */
  pdfUrl?: string | null;
}

export interface CurrentPayment {
  paymentId: number;
  method: PayMethod;
  status: ChargeStatus;
  amount: number;
  dueDate?: string | null;
  pix?: PixData | null;
  boleto?: BoletoData | null;
}

export interface PublicCharge {
  networkName: string;
  sellerName: string;
  description: string;
  amount: number;
  frequency: ChargeFrequency;
  customerName: string;
  status: ChargeStatus;
  allowedMethods: PayMethod[];
  lockedMethod?: PayMethod | null;
  paymentsEnabled?: boolean;
  card?: CardSummary | null;
  nextDueDate?: string | null;
  current?: CurrentPayment | null;
  /** Product block (spec 022); all null on legacy charges. */
  productName?: string | null;
  productDescription?: string | null;
  productImageUrl?: string | null;
  productAmount?: number | null;
  deliveryAmount?: number | null;
  isDonation?: boolean | null;
}

export interface PayStatusResponse {
  status: ChargeStatus;
  current?: { paymentId: number; status: ChargeStatus; method: PayMethod } | null;
}

export interface CardData {
  holderName: string;
  number: string;
  expiryMonth: string;
  expiryYear: string;
  ccv: string;
}

export interface CardHolderData {
  name: string;
  email: string;
  document: string;
  postalCode: string;
  addressNumber: string;
  phone: string;
}

export type CheckoutRequest =
  | { method: "pix" }
  | { method: "boleto" }
  | { method: "credit_card"; creditCard: CardData; holder: CardHolderData };

export interface CheckoutResponse {
  status: ChargeStatus;
  current?: CurrentPayment | null;
}

export interface ChangeCardResponse {
  card: CardSummary;
}

/** Result envelope used by the services (never throws). */
export interface ServiceResult<T> {
  ok: boolean;
  httpStatus: number;
  data?: T;
  /** Machine code from the API error body (see contract error table). */
  code?: string;
  message?: string;
}
