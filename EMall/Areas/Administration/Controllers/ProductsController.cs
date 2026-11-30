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
        IWebHostEnvironment environment,
        ILogger<ProductsController> logger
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
            IFormFile[]? imageFiles)
        {
            if (this.ModelState.IsValid is false)
            {
                await this.FillViewBagWithCategriesCastedAsSelectItems();
                return View(productModel);
            }

            if (imageFiles is null || imageFiles.Length != 5 || imageFiles.Any(file => file.Length == 0))
            {
                this.ModelState.AddModelError(nameof(imageFiles), "Качете точно пет снимки на продукта!");
                await this.FillViewBagWithCategriesCastedAsSelectItems();
                return View(productModel);
            }

            const long maxImageSize = 5 * 1024 * 1024;
            var allowedExtensions = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            {
                ".jpg", ".jpeg", ".png", ".webp"
            };
            var allowedContentTypes = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            {
                "image/jpeg", "image/png", "image/webp"
            };

            if (imageFiles.Any(file =>
                file.Length > maxImageSize
                || !allowedExtensions.Contains(Path.GetExtension(file.FileName))
                || !allowedContentTypes.Contains(file.ContentType)))
            {
                this.ModelState.AddModelError(
                    nameof(imageFiles),
                    "Всяка снимка трябва да е JPEG, PNG или WEBP и да е до 5 MB!"
                );
                await this.FillViewBagWithCategriesCastedAsSelectItems();
                return View(productModel);
            }

            var currentCategoryServiceModel
                = await categoryService.FindByName(productModel.Category.CategoryName!);
            productModel.Category = mapper.Map<CategoryViewModel>(currentCategoryServiceModel)
                ?? throw new WebException(UnableToMapCategoryServiceModelToCategoryViewModel);

            var savedImageUrls = new List<string>(5);
            var savedImagePaths = new List<string>(5);

            try
            {
                var imagesFolder = Path.Combine(environment.WebRootPath, "images", "products");
                Directory.CreateDirectory(imagesFolder);

                foreach (var imageFile in imageFiles)
                {
                    var extension = Path.GetExtension(imageFile.FileName).ToLowerInvariant();
                    var fileName = $"{Guid.NewGuid():N}{extension}";
                    var imagePath = Path.Combine(imagesFolder, fileName);
                    savedImagePaths.Add(imagePath);

                    await using var imageStream = System.IO.File.Create(imagePath);
                    await imageFile.CopyToAsync(imageStream);
                    savedImageUrls.Add($"/images/products/{fileName}");
                }
            }
            catch (IOException)
            {
                DeleteSavedImageFiles(savedImagePaths);
                this.ModelState.AddModelError(nameof(imageFiles), PictureCannotBeSaved);
                await this.FillViewBagWithCategriesCastedAsSelectItems();
                return View(productModel);
            }

            productModel.ImageUrls = savedImageUrls;
            var productServiceModel
                = mapper.Map<ProductServiceModel>(productModel)
                  ?? throw new WebException(UnableToMapProductViewModelToProductServiceModel);

            var successAdding = await productService.AddAsync(productServiceModel);

            if (successAdding)
            {
                this.TempData["SuccessAddingOfProduct"] = $"Successfully added product '{productModel.ProductName}'!";
                return RedirectToAction("Index", "AdminHome");
            }

            DeleteSavedImageFiles(savedImagePaths);
            this.TempData["UnsuccessfullAddingOfProduct"]
                = $"Product '{productModel.ProductName}' was not added! Something went wrong!";

            return RedirectToAction("Index", "AdminHome");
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

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete([FromForm] int productId)
        {
            var imageUrls = await productService.DeleteAndReturnImageUrlsAsync(productId);
            var failedImageDeletes = DeleteLocalProductImages(imageUrls);

            if (failedImageDeletes > 0)
            {
                this.TempData["ImageCleanupWarning"] =
                    $"Product is deleted, but {failedImageDeletes} was not removed from the server. Check the logs.";
            }
            else
            {
                this.TempData["SuccessDeleting"] = $"Product with ID {productId} was successfully deleted!";
            }

            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> Details([FromRoute] int? productId)
        {
            return Ok();
        }

        #region Private Functionality

        private static void DeleteSavedImageFiles(IEnumerable<string> imagePaths)
        {
            foreach (var imagePath in imagePaths)
            {
                if (System.IO.File.Exists(imagePath))
                {
                    System.IO.File.Delete(imagePath);
                }
            }
        }

        private int DeleteLocalProductImages(IEnumerable<string> imageUrls)
        {
            var webRootPath = Path.GetFullPath(environment.WebRootPath);
            var productImagesDirectory = Path.GetFullPath(
                Path.Combine(webRootPath, "images", "products")
            );
            var productImagesPrefix = productImagesDirectory + Path.DirectorySeparatorChar;
            var failedDeletes = 0;

            foreach (var imageUrl in imageUrls)
            {
                if (!imageUrl.StartsWith("/images/products/", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                var fileName = imageUrl["/images/products/".Length..];
                if (string.IsNullOrWhiteSpace(fileName)
                    || !string.Equals(fileName, Path.GetFileName(fileName), StringComparison.Ordinal))
                {
                    logger.LogWarning("Skipped invalid product image URL {ImageUrl}", imageUrl);
                    failedDeletes++;
                    continue;
                }

                var imagePath = Path.GetFullPath(Path.Combine(productImagesDirectory, fileName));
                if (!imagePath.StartsWith(productImagesPrefix, StringComparison.OrdinalIgnoreCase))
                {
                    logger.LogWarning("Skipped product image outside the product images directory: {ImageUrl}", imageUrl);
                    failedDeletes++;
                    continue;
                }

                try
                {
                    System.IO.File.Delete(imagePath);
                }
                catch (IOException exception)
                {
                    logger.LogError(exception, "Unable to delete product image {ImageUrl}", imageUrl);
                    failedDeletes++;
                }
                catch (UnauthorizedAccessException exception)
                {
                    logger.LogError(exception, "Access denied while deleting product image {ImageUrl}", imageUrl);
                    failedDeletes++;
                }
            }

            return failedDeletes;
        }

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