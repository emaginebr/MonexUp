import InvoiceSearchParam from "../../DTO/Domain/InvoiceSearchParam";
import ApiResponse from "../../DTO/Services/ApiResponse";
import InvoiceListPagedResult from "../../DTO/Services/InvoiceListPagedResult";
import IHttpClient from "../../Infra/Interface/IHttpClient";

export default interface IBillingService {
  init: (httpClient: IHttpClient) => void;
  searchInvoices: (param: InvoiceSearchParam, token: string) => Promise<ApiResponse<InvoiceListPagedResult>>;
}
