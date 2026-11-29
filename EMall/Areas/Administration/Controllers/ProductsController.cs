using AutoMapper;
using EMall.Core.ServiceModels;
using EMall.Core.Services.Interfaces;
using EMall.Exceptions;
using EMall.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using static EMall.Constants.WebConstants.ProductsController;

namespace EMall.Areas.Administration.Controllers
{
    public class ProductsController(
        ICategoryService categoryService,
        IProductService productService,
        IMapper mapper
    ) : AdminCoreController
    {
        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var categoryServiceModels 
                = await categoryService.GetAllCategoriesAsync();

            var categoryViewModels
                = mapper.Map<IEnumerable<CategoryViewModel>>(categoryServiceModels)
                 ?? throw new WebException(UnableToMapCategoryServiceModelsToCategoryViewModels);

            return View(categoryViewModels);
        }

        [HttpGet]
        public async Task<IActionResult> AddProduct()
        {
            var categoryServiceModels = await categoryService.GetAllCategoriesAsync();
            
            IEnumerable<SelectListItem> categorySelectItems = categoryServiceModels
                    .Select((category) => new SelectListItem 
                    {
                        Text = category.CategoryName,
                        Value = category.CategoryName
                    });

            ViewBag.Categories = categorySelectItems;
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> AddProduct([FromForm] ProductViewModel productModel)
        { 
            if (this.ModelState.IsValid is false)
            {
                return View(productModel);
            }

            // Add missing data of the category.
            var currentCategoryServiceModel 
                = await categoryService.FindByName(productModel.Category.CategoryName!);

            var currentCategoryViewModel
                = mapper.Map<CategoryViewModel>(currentCategoryServiceModel)
                 ?? throw new WebException(UnableToMapCategoryServiceModelToCategoryViewModel);

            // Complete the category mapping here manually.
            productModel.Category = currentCategoryViewModel;

            var productServiceModel
                = mapper.Map<ProductServiceModel>(productModel)
                  ?? throw new WebException(UnableToMapProductViewModelToProductServiceModel);

            var successAdding = await productService.AddAsync(productServiceModel);

            if (successAdding)
            {
                this.TempData["SuccessAddingOfProduct"] = $"Successfully added product '{productModel.ProductName}'!";
                return RedirectToAction("Index", "AdminHome");
            }
            else
            {
                this.TempData["UnsuccessfullAddingOfProduct"] 
                    = $"Product '{productModel.ProductName}' was not added! Something went wrong!";

                return RedirectToAction("Index", "AdminHome");
            }
        }

        // Снимки трябва да бъдат имплементирани първо.
        [HttpGet]
        public async Task<IActionResult> ShowProducts(int categoryId)
        {
            return Ok();
        }
    }
}