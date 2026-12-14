export default interface InvoiceFeeInfo {
    feeId: number;
    paymentId?: number | null;
    networkId?: number;
    userId?: number;
    amount: number;
    paidAt?: string;
    withdrawalDueDate?: string;
}
