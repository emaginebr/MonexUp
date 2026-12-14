namespace Core.Domain.Repository
{
    public interface IPaymentCustomerRepository<TModel, TFactory>
    {
        TModel GetByDocument(string document, TFactory factory);
        TModel Insert(TModel model, TFactory factory);
        TModel Update(TModel model, TFactory factory);
    }
}
