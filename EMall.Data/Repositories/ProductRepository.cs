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
        public async Task<IEnumerable<Product>> GetAllForCategoryAsync(int categoryId)
            => await this.DbContext.Products
                .Include(product => product.Category)
                .Include(product => product.Images)
                .Where(product => product.CategoryId == categoryId)
                .AsNoTracking()
                .ToListAsync();

        public async Task<Product> FindWithDetailsByIdAsync(int id)
            => await this.DbContext.Products
                .Include(product => product.Images)
                .Include(product => product.Category)
                .AsNoTracking()
                .FirstOrDefaultAsync(product => product.ProductId == id)
                ?? throw new DbException(NoSuchProductInDb);

        public async Task<IEnumerable<string>> UpdateAsync(Product product, bool replaceImages)
        {
            var existingProduct = await this.DbContext.Products
                .Include(current => current.Images)
                .FirstOrDefaultAsync(current => current.ProductId == product.ProductId)
                ?? throw new DbException(NoSuchProductInDb);

            existingProduct.ProductName = product.ProductName;
            existingProduct.Description = product.Description;
            existingProduct.Price = product.Price;
            existingProduct.StockQuantity = product.StockQuantity;
            existingProduct.CategoryId = product.CategoryId;
            existingProduct.Claims = product.Claims;

            string[] oldImageUrls = [];
            if (replaceImages)
            {
                oldImageUrls = existingProduct.Images
                    .Select(image => image.ImageUrl)
                    .ToArray();
                this.DbContext.ProductImages.RemoveRange(existingProduct.Images);
                existingProduct.Images = product.Images;
            }

            await this.DbContext.SaveChangesAsync();
            return oldImageUrls;
        }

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

            var imageUrls = productEntity.Images
                .Select(image => image.ImageUrl)
                .ToArray();

            await this.DeleteAsync(id);
            return imageUrls;
        }
    }
}