import BusinessResult from "../../DTO/Business/BusinessResult";
import InvoiceSearchParam from "../../DTO/Domain/InvoiceSearchParam";
import InvoiceListPagedResult from "../../DTO/Services/InvoiceListPagedResult";
import IBillingService from "../../Services/Interfaces/IBillingService";

export default interface IBillingBusiness {
  init: (service: IBillingService) => void;
  searchInvoices: (param: InvoiceSearchParam) => Promise<BusinessResult<InvoiceListPagedResult>>;
}
