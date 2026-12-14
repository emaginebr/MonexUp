import OrderInfo from "../Domain/OrderInfo";
import OrderListPagedInfo from "../Domain/OrderListPagedInfo";
import OrderProviderResult from "./OrderProviderResult";
import ProviderResult from "./ProviderResult";


interface IOrderProvider {
    loading: boolean;
    loadingUpdate: boolean;
    loadingSearch: boolean;

    order: OrderInfo;
    searchResult: OrderListPagedInfo;

    search: (networkId: number, userId: number, sellerId: number, pageNum: number) => Promise<ProviderResult>;
    getById: (orderId: number) => Promise<OrderProviderResult>;
    update: (order: OrderInfo) => Promise<OrderProviderResult>;
    listInvoices: (orderId: number) => Promise<{ sucesso: boolean; invoices: any[]; mensagemErro?: string }>;
    getInvoice: (orderId: number, invoiceId: number) => Promise<{ sucesso: boolean; invoice: any | null; mensagemErro?: string }>;
}

export default IOrderProvider;
