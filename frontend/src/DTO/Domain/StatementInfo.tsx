export default interface StatementInfo {
    paymentId?: number | null;
    feeId: number;
    networkId?: number;
    networkName?: string;
    userId?: number;
    buyerName?: string;
    sellerId?: number;
    sellerName?: string;
    description?: string;
    amount: number;
    paidAt?: string;
    withdrawalDueDate?: string;
    reversed: boolean;
    status: string;
}
