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
    }
}