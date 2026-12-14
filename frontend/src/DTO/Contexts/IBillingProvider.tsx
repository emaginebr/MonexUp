import InvoiceSearchParam from "../Domain/InvoiceSearchParam";
import ProviderResult from "./ProviderResult";

/** Envelope returned by BillingProvider.searchInvoices — mirrors OrderProvider.search
 *  but adds the paged invoice list inline so callers don't need a second read. */
export interface BillingSearchInvoicesResult extends ProviderResult {
  invoices: any[];
  pageNum: number;
  pageCount: number;
  totalCount: number;
}

interface IBillingProvider {
  loading: boolean;

  searchInvoices: (param: InvoiceSearchParam) => Promise<BillingSearchInvoicesResult>;
}

export default IBillingProvider;
