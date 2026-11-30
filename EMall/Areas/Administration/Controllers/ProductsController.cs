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
        IMapper mapper,
        IWebHostEnvironment environment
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
        public async Task<IActionResult> AddProduct(
            [FromForm] ProductViewModel productModel,
            IFormFile? imageFile)
        {
            if (this.ModelState.IsValid is false)
            {
                await this.FillViewBagWithCategriesCastedAsSelectItems();
                return View(productModel);
            }

            if (imageFile is null || imageFile.Length == 0)
            {
                this.ModelState.AddModelError(nameof(imageFile), ChoosePictureForTheProduct);
                await this.FillViewBagWithCategriesCastedAsSelectItems();
                return View(productModel);
            }

            const long maxImageSize = 5 * 1024 * 1024; //=> 5 MB max image size.

            var allowedExtensions = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            {
                ".jpg", ".jpeg", ".png", ".webp"
            };

            var allowedContentTypes = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            {
                "image/jpeg", "image/png", "image/webp"
            };

            var extension = Path.GetExtension(imageFile.FileName);

            bool isNotValidImage =
                imageFile.Length > maxImageSize ||
                allowedExtensions.Contains(extension) is false ||
                allowedContentTypes.Contains(imageFile.ContentType) is false;

            if (isNotValidImage){
                this.ModelState.AddModelError(nameof(imageFile),InvalidPicture);
                await this.FillViewBagWithCategriesCastedAsSelectItems();
                return View(productModel);
            }

            string? savedImageUrl = null;
            string? savedImagePath = null;

            try
            {
                var imagesFolder = Path.Combine(environment.WebRootPath, "images", "products");
                Directory.CreateDirectory(imagesFolder);

                var fileName = $"{Guid.NewGuid():N}{extension.ToLowerInvariant()}";
                savedImagePath = Path.Combine(imagesFolder, fileName);
                await using var imageStream = System.IO.File.Create(savedImagePath);
                await imageFile.CopyToAsync(imageStream);
                savedImageUrl = $"/images/products/{fileName}";
            }
            catch (IOException)
            {
                this.ModelState.AddModelError(nameof(imageFile), PictureCannotBeSaved);
                await this.FillViewBagWithCategriesCastedAsSelectItems();
                return View(productModel);
            }

            // Add missing data of the category.
            var currentCategoryServiceModel 
                = await categoryService.FindByName(productModel.Category.CategoryName!);

            var currentCategoryViewModel
                = mapper.Map<CategoryViewModel>(currentCategoryServiceModel)
                 ?? throw new WebException(UnableToMapCategoryServiceModelToCategoryViewModel);

            // Complete the category mapping here manually + image relative URI mapping.
            productModel.Category = currentCategoryViewModel;
            productModel.ImageUrl = savedImageUrl;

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
                if (savedImagePath is not null)
                {
                    System.IO.File.Delete(savedImagePath);
                }

                this.TempData["UnsuccessfullAddingOfProduct"] 
                    = $"Product '{productModel.ProductName}' was not added! Something went wrong!";

                return RedirectToAction("Index", "AdminHome");
            }
        }

        [HttpGet]
        public async Task<IActionResult> ShowProducts(int categoryId)
        {
            // Find the products of the current category.
            var categoryServiceModels
                = await categoryService.GetAllCategoriesAsync();

            var currentCategory = categoryServiceModels
                .FirstOrDefault((category) => category.CategoryId == categoryId);

            var productServiceModels = currentCategory!.Products;
            var productViewModels = mapper.Map<IEnumerable<ProductViewModel>>(productServiceModels);
            return View(productViewModels);
        }

        // Да се дебъгне изтриването! SoftDelete не работи!
        [HttpGet]
        public async Task<IActionResult> Delete([FromQuery] int productId)
        {
            await productService.DeleteAsync(productId);
            this.TempData["SuccessDeleting"] = $"Successfull deleting of product with ID {productId}!";
            return RedirectToAction(nameof(Index));
        }

        #region Private Functionality

        private async Task FillViewBagWithCategriesCastedAsSelectItems()
        {
            var categoryServiceModels = await categoryService.GetAllCategoriesAsync();

            IEnumerable<SelectListItem> categorySelectItems = categoryServiceModels
                .Select(category => new SelectListItem
                {
                    Text = category.CategoryName,
                    Value = category.CategoryName
                });

            ViewBag.Categories = categorySelectItems;
        }

        #endregion
    }
}