import BusinessResult from "../../DTO/Business/BusinessResult";
import AuthSession from "../../DTO/Domain/AuthSession";
import OrderInfo from "../../DTO/Domain/OrderInfo";
import OrderListPagedInfo from "../../DTO/Domain/OrderListPagedInfo";
import IOrderService from "../../Services/Interfaces/IOrderService";
import AuthFactory from "../Factory/AuthFactory";
import IOrderBusiness from "../Interfaces/IOrderBusiness";

let _orderService: IOrderService;

const OrderBusiness: IOrderBusiness = {
  init: function (orderService: IOrderService): void {
    _orderService = orderService;
  },
  search: async (networkId: number, userId: number, sellerId: number, pageNum: number) => {
    try {
      let ret: BusinessResult<OrderListPagedInfo>;
      let session: AuthSession = AuthFactory.AuthBusiness.getSession();
      if (!session) {
        return {
          ...ret,
          sucesso: false,
          mensagem: "Not logged"
        };
      }
      let retServ = await _orderService.search(networkId, userId, sellerId, pageNum, session.token);
      if (retServ.success) {
        let orderPaged: OrderListPagedInfo;
        orderPaged = {
          ...orderPaged,
          orders: retServ.data.orders,
          pageNum: retServ.data.pageNum,
          pageCount: retServ.data.pageCount
        }
        return {
          ...ret,
          dataResult: orderPaged,
          sucesso: true
        };
      } else {
        return {
          ...ret,
          sucesso: false,
          mensagem: retServ.messageError
        };
      }
    } catch {
      throw new Error("Failed to get user by email");
    }
  },
  getById: async (orderId: number) => {
    try {
      let ret: BusinessResult<OrderInfo>;
      let session: AuthSession = AuthFactory.AuthBusiness.getSession();
      if (!session) {
        return {
          ...ret,
          sucesso: false,
          mensagem: "Not logged"
        };
      }
      let retServ = await _orderService.getById(orderId, session.token);
      if (retServ.success) {
        return {
          ...ret,
          dataResult: retServ.data,
          sucesso: true
        };
      } else {
        return {
          ...ret,
          sucesso: false,
          mensagem: retServ.messageError
        };
      }
    } catch {
      throw new Error("Failed to get user by email");
    }
  },
  update: async (order: OrderInfo) => {
    try {
      let ret: BusinessResult<OrderInfo>;
      let session: AuthSession = AuthFactory.AuthBusiness.getSession();
      if (!session) {
        return { ...ret, sucesso: false, mensagem: "Not logged" };
      }
      let retServ = await _orderService.update(order, session.token);
      if (retServ.success) {
        return { ...ret, dataResult: retServ.data, sucesso: true };
      }
      return { ...ret, sucesso: false, mensagem: retServ.messageError };
    } catch {
      throw new Error("Failed to update order");
    }
  },
  listInvoices: async (orderId: number) => {
    try {
      let ret: BusinessResult<any[]>;
      let session: AuthSession = AuthFactory.AuthBusiness.getSession();
      if (!session) {
        return { ...ret, sucesso: false, mensagem: "Not logged" };
      }
      let retServ = await _orderService.listInvoices(orderId, session.token);
      if (retServ.success) {
        return { ...ret, dataResult: retServ.data || [], sucesso: true };
      }
      return { ...ret, sucesso: false, mensagem: retServ.messageError };
    } catch {
      throw new Error("Failed to list invoices");
    }
  },
  getInvoice: async (orderId: number, invoiceId: number) => {
    try {
      let ret: BusinessResult<any>;
      let session: AuthSession = AuthFactory.AuthBusiness.getSession();
      if (!session) {
        return { ...ret, sucesso: false, mensagem: "Not logged" };
      }
      let retServ = await _orderService.getInvoice(orderId, invoiceId, session.token);
      if (retServ.success) {
        return { ...ret, dataResult: retServ.data, sucesso: true };
      }
      return { ...ret, sucesso: false, mensagem: retServ.messageError };
    } catch {
      throw new Error("Failed to get invoice");
    }
  }
}

export default OrderBusiness;
