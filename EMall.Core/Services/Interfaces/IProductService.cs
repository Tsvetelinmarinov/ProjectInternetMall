using EMall.Core.ServiceModels;

namespace EMall.Core.Services.Interfaces
{
    /// <summary>
    ///  Communicates with ProductRepository and serves ProductsController.
    /// </summary>
    public interface IProductService
    {
        /// <summary>
        ///  Adds product to the database.
        /// </summary>
        /// <param name="productServiceModel">
        ///  The <see cref="ProductServiceModel"/> DTO with the product information.
        /// </param>
        /// <returns>True - if successfully added entity, otherwise return False</returns>
        Task<bool> AddAsync(ProductServiceModel? productServiceModel);

        /// <summary>
        ///  Deletes product from the database.
        /// </summary>
        /// <param name="id">The id of the product.</param>
        Task DeleteAsync(int id);
    }
}