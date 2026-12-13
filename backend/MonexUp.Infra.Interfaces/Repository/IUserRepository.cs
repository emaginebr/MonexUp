namespace Core.Domain.Repository
{
    public interface IUserRepository<TModel, TFactory>
    {
        TModel Insert(TModel model, TFactory factory);
        TModel Update(TModel model, TFactory factory);
        TModel GetById(long userId, TFactory factory);
        TModel GetByEmail(string email, TFactory factory);
        TModel GetBySlug(string slug, TFactory factory);
        bool ExistEmail(string email);
        bool ExistSlug(long userId, string slug);
    }
}
