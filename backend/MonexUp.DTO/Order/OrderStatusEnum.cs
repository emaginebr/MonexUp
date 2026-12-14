namespace MonexUp.DTO.Order
{
    /// <summary>Situação da cobrança (monexup_orders.status).</summary>
    public enum OrderStatusEnum
    {
        Pending = 1,
        Paid = 2,
        Active = 3,
        Overdue = 4,
        UnderReview = 5,
        Refunded = 6,
        Canceled = 7
    }
}
