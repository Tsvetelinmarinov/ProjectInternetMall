using AutoMapper;
using EMall.Core.Exceptions;
using EMall.Core.ServiceModels;
using EMall.Core.Services.Interfaces;
using EMall.Data.EntityModels;
using EMall.Data.Repositories.Interfaces;
using static EMall.Core.Common.ServiceConstants.ProductRelated;

namespace EMall.Core.Services
{
    /// <summary>
    ///  Communicates with ProductRepository and serves ProductsController.
    /// </summary>
    public class ProductService(IProductRepository productRepository, IMapper mapper)
        : IProductService
    {
        /// <summary>
        /// Gets all products that belong to a category.
        /// </summary>
        /// <param name="categoryId">The identifier of the category.</param>
        /// <returns>A task that represents the asynchronous operation. The task result contains the products in the specified
        /// category.</returns>
        public async Task<IEnumerable<ProductServiceModel>> GetAllProductsForCategory(int categoryId)
        {
            if (categoryId < 1 || categoryId > 6)
            {
                throw new ServiceException(InvalidProductCategoryId);
            }

            var productEntities = await productRepository.GetAllForCategoryAsync(categoryId);
            var productServiceModels = mapper.Map<IEnumerable<ProductServiceModel>>(productEntities);
            return productServiceModels;
        }

        /// <summary>
        ///  Adds product to the database.
        /// </summary>
        /// <param name="productServiceModel">
        ///  The <see cref="ProductServiceModel"/> DTO with the product information.
        /// </param>
        /// <returns>True - if successfully added entity, otherwise return False</returns>
        public async Task<bool> AddAsync(ProductServiceModel? productServiceModel)
        {
            var productEntity = mapper.Map<Product>(productServiceModel)
                ?? throw new ServiceException(UnableToMapProductServiceModelToProduct);

            productEntity.CategoryId = productEntity.Category!.CategoryId;
            productEntity.Category = null; //=> I left only the ID here, because ASP.NET will try to add the
                                           //=> category as new one, and will throw an exception.
            try
            {
                await productRepository.AddAsync(productEntity);
                return true;
            }
            catch
            {
                return false; //=> False, if any error.
            }
        }

        public async Task<IEnumerable<string>> UpdateAsync(ProductServiceModel productServiceModel, bool replaceImages)
        {
            ArgumentNullException.ThrowIfNull(productServiceModel);

            var productEntity = mapper.Map<Product>(productServiceModel)
                ?? throw new ServiceException(UnableToMapProductServiceModelToProduct);

            productEntity.CategoryId = productServiceModel.Category?.CategoryId
                ?? throw new ServiceException("A product category is required for update.");
            productEntity.Claims = productServiceModel.Claims
                .Select(claim => new ProductClaim
                {
                    ClaimName = claim.ClaimName,
                    ClaimValue = claim.ClaimValue
                })
                .ToList();

            return await productRepository.UpdateAsync(productEntity, replaceImages);
        }

        /// <summary>
        ///  Deletes product from the database.
        /// </summary>
        /// <param name="id">The id of the product.</param>
        public async Task DeleteAsync(int id)
        {
            if (id <= 0)
            {
                throw new ServiceException(ProductIdShouldNotBeNegativeOrZero);
            }

            await productRepository.DeleteAsync(id);
        }

        /// <summary>
        ///  Deletes product from the database and returns collection
        ///  of the product image urls for future phisycal deleting.
        /// </summary>
        /// <param name="id">The ID of the product to be deleted.</param>
        /// <returns><see cref="IEnumerable{string}"/> with the product image urls.</returns>
        public async Task<IEnumerable<string>> DeleteAndReturnImageUrlsAsync(int id)
        {
            if (id <= 0)
            {
                throw new ServiceException(ProductIdShouldNotBeNegativeOrZero);
            }

            var imageUrls = await productRepository.DeleteAndReturnImageUrlsAsync(id);
            return imageUrls;
        }

        /// <summary>
        /// Finds a product by its identifier.
        /// </summary>
        /// <param name="id">The product identifier.</param>
        /// <returns>
        ///  A task that represents the asynchronous operation. The task result contains the product with the specified
        ///  identifier.
        /// </returns>
        public async Task<ProductServiceModel> FindByIdAsync(int id)
        {
            if (id <= 0)
            {
                throw new ServiceException(InvalidProductId);
            }

            var product = await productRepository.FindWithDetailsByIdAsync(id);

            var productServiceModel = mapper.Map<ProductServiceModel>(product)
                ?? throw new ServiceException(UnableToMapProductToProductServiceModel);

            return productServiceModel;
        }
    }
}