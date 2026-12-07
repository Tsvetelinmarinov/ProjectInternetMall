using AutoMapper;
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
        public async Task<IActionResult> LoadProducts(
            int categoryId,
            string? searchTerm = null,
            string? sortBy = "name",
            string? sortDirectory = "asc",
            int page = 1
        ){
            const int pageSize = 20;
            var products = await this._productService.GetAllProductsForCategory(categoryId);

            var productViewModels = this._autoMapper.Map<IEnumerable<ProductViewModel>>(products)
                ?? throw new WebException(UnableToMapProductServiceModelsToProductViewModels);

            searchTerm = searchTerm?.Trim() ?? string.Empty;
            sortBy = sortBy?.ToLowerInvariant() == "price" ? "price" : "name";
            sortDirectory = string.Equals(sortDirectory, "desc", StringComparison.OrdinalIgnoreCase)
                ? "desc"
                : "asc";

            var filteredProducts = productViewModels.Where(product =>
                string.IsNullOrEmpty(searchTerm)
                || product.ProductName.Contains(searchTerm, StringComparison.CurrentCultureIgnoreCase)
                || (product.Description ?? string.Empty).Contains(searchTerm, StringComparison.CurrentCultureIgnoreCase));

            filteredProducts = (sortBy, sortDirectory) switch
            {
                ("price", "desc") => filteredProducts.OrderByDescending(product => product.Price),
                ("price", _) => filteredProducts.OrderBy(product => product.Price),
                ("name", "desc") => filteredProducts.OrderByDescending(product => product.ProductName, StringComparer.CurrentCultureIgnoreCase),
                _ => filteredProducts.OrderBy(product => product.ProductName, StringComparer.CurrentCultureIgnoreCase)
            };

            var matchingProducts = filteredProducts.ToList();
            var totalPages = Math.Max(1, (int)Math.Ceiling(matchingProducts.Count / (double)pageSize));
            var currentPage = Math.Clamp(page, 1, totalPages);
            var pageProducts = matchingProducts
                .Skip((currentPage - 1) * pageSize)
                .Take(pageSize)
                .ToList();

            ViewBag.CategoryId = categoryId;
            ViewBag.SearchTerm = searchTerm;
            ViewBag.SortBy = sortBy;
            ViewBag.SortDirectory = sortDirectory;

            var catalogViewModel = new ProductCatalogViewModel
            {
                Products = pageProducts,
                CurrentPage = currentPage,
                TotalPages = totalPages,
                TotalItems = matchingProducts.Count,
                PageSize = pageSize
            };

            if (Request.Headers.XRequestedWith == "XMLHttpRequest")
            {
                return PartialView("_ProductSearchResults", catalogViewModel);
            }

            return View(catalogViewModel);
        }

        [HttpGet]
        public async Task<IActionResult> Details([FromQuery] int productId)
        {
            var productServiceModel = await this._productService.FindByIdAsync(productId);

            var productViewModel
                = this._autoMapper.Map<ProductViewModel>(productServiceModel);

            return View(productViewModel);
        }
    }
}