using AutoMapper;
using EMall.Core.Services.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace EMall.Controllers
{
    public class ProductsController(IProductService productService, IMapper autoMapper) : CoreController
    {
        // Products service
        private readonly IProductService _productService = productService;

        //AutoMapper for mapping ProductServiceModel -> ProductViewModel.
        private readonly IMapper _autoMapper = autoMapper;


        [HttpGet]
        public IActionResult LoadProducts(int categoryId)
            => View(this._productService.GetAllProductsForCategory(categoryId));
    }
}