using EMall.Data.DatabaseContext;
using EMall.Data.EntityModels;
using EMall.Data.Exceptions;
using EMall.Data.Repositories.Base;
using EMall.Data.Repositories.Interfaces;
using Microsoft.EntityFrameworkCore;
using static EMall.Data.EntityModels.Common.DbConstants.ProductRelated;

namespace EMall.Data.Repositories
{
    /// <summary>
    ///  Servers ProductService and communicates with the database.
    /// </summary>
    public class ProductRepository(ApplicationDbContext dbContext) :
        RepositoryBase<Product>(dbContext),
        IProductRepository
    {
        /// <summary>
        ///  Deletes product from the database and
        ///  returns collection of five image urls for future deliting.
        /// </summary>
        /// <param name="id">The ID of the product to be deleted.</param>
        /// <returns>
        ///  <see cref="IEnumerable{string}"/> with the URL`s of the five images of the product.
        /// </returns>
        public async Task<IEnumerable<string>> DeleteAndReturnImageUrlsAsync(int id)
        {
            var productEntity = await this
                .DbContext
                .Products
                .AsNoTracking()
                .Include((product) => product.Images)
                .FirstOrDefaultAsync((product) => product.ProductId == id)
                ?? throw new DbException(NoSuchProductInDb);

            var imageUrls = productEntity
                .Images
                .Select((image) => new string($"{image.ImageUrl}"));

            if (imageUrls is null || imageUrls.Any() is false)
            {
                throw new DbException(NoImagesFromDb);
            }

            await this.DeleteAsync(id);
            return imageUrls;
        }
    }
}