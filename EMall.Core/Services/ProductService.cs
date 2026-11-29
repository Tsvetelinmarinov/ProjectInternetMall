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
    }
}