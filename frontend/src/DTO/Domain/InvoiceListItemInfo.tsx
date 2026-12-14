import { PaymentInfo } from "../../types/payment";

/**
 * InvoiceListItemInfo — row returned by POST /Billing/searchInvoices
 * (PaymentInfo plus the order context needed to render the row).
 */
type InvoiceListItemInfo = PaymentInfo & {
  orderId: number;
  customerName: string;
  description: string;
  networkId: number;
  sellerName?: string | null;
};

export default InvoiceListItemInfo;
