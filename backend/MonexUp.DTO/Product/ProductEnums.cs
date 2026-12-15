namespace MonexUp.DTO.Product
{
    /// <summary>Tipo de preço: 1 fixo, 2 livre (o valor é informado na cobrança).</summary>
    public enum ProductPriceTypeEnum
    {
        Fixed = 1,
        Free = 2
    }

    /// <summary>Tipo de comissão do produto: 1 porcentagem, 2 valor fixo.</summary>
    public enum ProductCommissionTypeEnum
    {
        Percent = 1,
        Fixed = 2
    }

    /// <summary>Tipo do produto: 1 compra (avulsa), 2 assinatura (recorrente).</summary>
    public enum ProductTypeEnum
    {
        Purchase = 1,
        Subscription = 2
    }

    /// <summary>Situação do produto: 1 ativo, 2 inativo.</summary>
    public enum ProductStatusEnum
    {
        Active = 1,
        Inactive = 2
    }
}
