using EMall.Data.EntityModels;
using EMall.Data.Repositories.Interfaces.Base;

namespace EMall.Data.Repositories.Interfaces
{
    /// <summary>
    ///  Servers ProductService and communicates with the database.
    /// </summary>
    public interface IProductRepository : IBaseRepository<Product>
    {
        /// <summary>
        /// Gets all products that belong to the specified category.
        /// </summary>
        /// <param name="categoryId">The identifier of the category.</param>
        /// <returns>A task that represents the asynchronous operation. The task result contains all products in the category.</returns>
        Task<IEnumerable<Product>> GetAllForCategoryAsync(int categoryId);

        /// <summary>
        /// Gets a product with its detail-page relationships loaded.
        /// </summary>
        /// <param name="id">The product identifier.</param>
        /// <returns>The product with its images, category, and claims.</returns>
        Task<Product> FindWithDetailsByIdAsync(int id);

        /// <summary>
        /// Updates an existing product.
        /// </summary>
        /// <param name="product">The product to update.</param>
        /// <param name="replaceImages">Whether to replace the product's existing images.</param>
        /// <returns>A task that represents the asynchronous operation. The value contains collection strings associated with the
        /// update.</returns>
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