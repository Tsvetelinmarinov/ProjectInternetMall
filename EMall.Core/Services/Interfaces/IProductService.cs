using EMall.Core.ServiceModels;
using EMall.Data.EntityModels;

namespace EMall.Core.Services.Interfaces
{
    /// <summary>
    ///  Communicates with ProductRepository and serves ProductsController.
    /// </summary>
    public interface IProductService
    {
        /// <summary>
        /// Gets all products that belong to a category.
        /// </summary>
        /// <param name="categoryId">The identifier of the category.</param>
        /// <returns>A task that represents the asynchronous operation. The task result contains the products in the specified
        /// category.</returns>
        Task<IEnumerable<ProductServiceModel>> GetAllProductsForCategory(int categoryId);

        /// <summary>
        ///  Adds product to the database.
        /// </summary>
        /// <param name="productServiceModel">
        ///  The <see cref="ProductServiceModel"/> DTO with the product information.
        /// </param>
        /// <returns>True - if successfully added entity, otherwise return False</returns>
        Task<bool> AddAsync(ProductServiceModel? productServiceModel);

        Task<IEnumerable<string>> UpdateAsync(ProductServiceModel productServiceModel, bool replaceImages);

        /// <summary>
        ///  Deletes product from the database.
        /// </summary>
        /// <param name="id">The id of the product.</param>
        Task DeleteAsync(int id);

        /// <summary>
        ///  Deletes product from the database and returns collection
        ///  of the product image urls for future phisycal deleting.
        /// </summary>
        /// <param name="id">The ID of the product to be deleted.</param>
        /// <returns><see cref="IEnumerable{string}"/> with the product image urls.</returns>
        Task<IEnumerable<string>> DeleteAndReturnImageUrlsAsync(int id);

        /// <summary>
        /// Finds a product by its identifier.
        /// </summary>
        /// <param name="id">The product identifier.</param>
        /// <returns>
        ///  A task that represents the asynchronous operation. The task result contains the product with the specified
        ///  identifier.
        /// </returns>
        Task<ProductServiceModel> FindByIdAsync(int id);
    }
}