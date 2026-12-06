using EMall.Data.EntityModels;
using EMall.Data.Repositories.Interfaces.Base;

namespace EMall.Data.Repositories.Interfaces
{
    /// <summary>
    ///  Servers ProductService and communicates with the database.
    /// </summary>
    public interface IProductRepository : IBaseRepository<Product>
    {
        Task<IEnumerable<Product>> GetAllForCategoryAsync(int categoryId);

        Task<IEnumerable<string>> UpdateAsync(Product product, bool replaceImages);

        /// <summary>
        ///  Deletes product from the database and
        ///  returns collection of five image urls for future deliting.
        /// </summary>
        /// <param name="id">The ID of the product to be deleted.</param>
        /// <returns>
        ///  <see cref="IEnumerable{string}"/> with the URL`s of the five images of the product.
        /// </returns>
        Task<IEnumerable<string>> DeleteAndReturnImageUrlsAsync(int id);
    }
}