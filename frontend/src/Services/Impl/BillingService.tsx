import InvoiceSearchParam from "../../DTO/Domain/InvoiceSearchParam";
import InvoiceListPagedResult from "../../DTO/Services/InvoiceListPagedResult";
import IHttpClient from "../../Infra/Interface/IHttpClient";
import IBillingService from "../Interfaces/IBillingService";

let _httpClient: IHttpClient;

const BillingService: IBillingService = {
  init(httpClient: IHttpClient) {
    _httpClient = httpClient;
  },
  searchInvoices(param: InvoiceSearchParam, token: string) {
    return _httpClient.doPostAuth<InvoiceListPagedResult>("/Billing/searchInvoices", param, token);
  },
};

export default BillingService;
