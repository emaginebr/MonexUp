namespace MonexUp.DTO.Product
{
    /// <summary>Descrição e foto principal atuais do produto, para a página pública de pagamento (não serializado direto).</summary>
    public class ProductPresentationInfo
    {
        public string Description { get; set; }
        public string MainImageUrl { get; set; }
    }
}
