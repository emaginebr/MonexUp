import OrderInfo from "../../DTO/Domain/OrderInfo";
import OrderListPagedResult from "../../DTO/Services/OrderListPagedResult";
import IHttpClient from "../../Infra/Interface/IHttpClient";
import IOrderService from "../Interfaces/IOrderService";

let _httpClient: IHttpClient;

const OrderService: IOrderService = {
    init: function (htppClient: IHttpClient): void {
        _httpClient = htppClient;
    },
    search: async (networkId: number, userId: number, sellerId: number, pageNum: number, token: string) => {
        return await _httpClient.doPostAuth<OrderListPagedResult>("/Order/search", {
            networkId: networkId,
            userId: userId,
            sellerId: sellerId,
            pageNum: pageNum
        }, token);
    },
    getById: async (orderId: number, token: string) => {
        return await _httpClient.doGetAuth<OrderInfo>("/Order/getById/" + orderId, token);
    },
    update: async (order: OrderInfo, token: string) => {
        return await _httpClient.doPostAuth<OrderInfo>("/Order/update", order, token);
    },
    listInvoices: async (orderId: number, token: string) => {
        return await _httpClient.doGetAuth<any[]>("/Order/listInvoices/" + orderId, token);
    },
    getInvoice: async (orderId: number, invoiceId: number, token: string) => {
        return await _httpClient.doGetAuth<any>("/Order/getInvoice/" + orderId + "/" + invoiceId, token);
    }
}

export default OrderService;
