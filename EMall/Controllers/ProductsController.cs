using AutoMapper;
using Azure;
using EMall.Core.ServiceModels;
using EMall.Core.Services.Interfaces;
using EMall.Exceptions;
using EMall.ViewModels;
using Microsoft.AspNetCore.Mvc;
using static EMall.Constants.WebConstants.ProductsController;

namespace EMall.Controllers
{
    public class ProductsController(IProductService productService, IMapper autoMapper) : CoreController
    {
        // Products service
        private readonly IProductService _productService = productService;

        //AutoMapper for mapping ProductServiceModel -> ProductViewModel.
        private readonly IMapper _autoMapper = autoMapper;


        [HttpGet]
        public async Task<IActionResult> LoadProducts(int categoryId, int page = 1)
        {
            const int pageSize = 20;
            var products = await this._productService.GetAllProductsForCategory(categoryId);

            var productViewModels = this._autoMapper.Map<IEnumerable<ProductViewModel>>(products)
                ?? throw new WebException(UnableToMapProductServiceModelsToProductViewModels);

            var allProducts = productViewModels.ToList();
            var totalPages = Math.Max(1, (int)Math.Ceiling(allProducts.Count / (double)pageSize));
            var currentPage = Math.Clamp(page, 1, totalPages);

            ViewBag.CategoryId = categoryId;

            var catalogViewModel = new ProductCatalogViewModel
            {
                Products = [.. 
                    allProducts
                        .Skip((currentPage - 1) * pageSize)
                        .Take(pageSize)
                ],
                CurrentPage = currentPage,
                TotalPages = totalPages,
                TotalItems = allProducts.Count,
                PageSize = pageSize
            };

            return View(catalogViewModel);
        }
    }
}