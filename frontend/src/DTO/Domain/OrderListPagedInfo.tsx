import OrderInfo from "./OrderInfo";

export default interface OrderListPagedInfo {
    orders: OrderInfo[];
    pageNum: number;
    pageCount: number;
  }