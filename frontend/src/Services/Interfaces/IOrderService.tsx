import OrderInfo from "../../DTO/Domain/OrderInfo";
import OrderListPagedResult from "../../DTO/Services/OrderListPagedResult";
import ApiResponse from "../../DTO/Services/ApiResponse";
import IHttpClient from "../../Infra/Interface/IHttpClient";

export default interface IOrderService {
    init: (httpClient: IHttpClient) => void;
    search: (networkId: number, userId: number, sellerId: number, pageNum: number, token: string) => Promise<ApiResponse<OrderListPagedResult>>;
    getById: (orderId: number, token: string) => Promise<ApiResponse<OrderInfo>>;
    update: (order: OrderInfo, token: string) => Promise<ApiResponse<OrderInfo>>;
    listInvoices: (orderId: number, token: string) => Promise<ApiResponse<any[]>>;
    getInvoice: (orderId: number, invoiceId: number, token: string) => Promise<ApiResponse<any>>;
}
