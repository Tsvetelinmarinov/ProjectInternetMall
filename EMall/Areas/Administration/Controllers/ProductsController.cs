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
        public async Task<IActionResult> ShowProducts(
            int categoryId,
            string? sortBy = "name",
            string? sortDirectory = "asc",
            string? searchTerm = null,
            int page = 1)
        {
            var categoryServiceModels 
                = await categoryService.GetAllCategoriesAsync();

            var currentCategory 
                = categoryServiceModels.FirstOrDefault(category => category.CategoryId == categoryId);

            if (currentCategory is null)
            {
                return NotFound();
            }

            var productViewModels = mapper.Map<IEnumerable<ProductViewModel>>(currentCategory.Products)
                ?? throw new WebException(UnableToMapProductServiceModelToProductViewModel);

            sortBy = sortBy?.ToLowerInvariant() switch
            {
                "price" => "price",
                _ => "name"
            };

            sortDirectory 
                = string.Equals(sortDirectory, "desc", StringComparison.OrdinalIgnoreCase)
                    ? "desc" : "asc";

            searchTerm = searchTerm?.Trim() ?? string.Empty;

            var filteredProducts = productViewModels
                .Where(product => string.IsNullOrEmpty(searchTerm)
                    || product.ProductName.Contains(searchTerm, StringComparison.CurrentCultureIgnoreCase)
                    || (product.Description ?? string.Empty).Contains(searchTerm, StringComparison.CurrentCultureIgnoreCase)
                );

            filteredProducts = (sortBy, sortDirectory) switch
            {
                ("price", "desc") => filteredProducts.OrderByDescending(product => product.Price),
                ("price", _) => filteredProducts.OrderBy(product => product.Price),
                ("name", "desc") => filteredProducts.OrderByDescending(product => product.ProductName, StringComparer.CurrentCultureIgnoreCase),
                _ => filteredProducts.OrderBy(product => product.ProductName, StringComparer.CurrentCultureIgnoreCase)
            };

            const int pageSize = 20;
            var matchingProducts = filteredProducts.ToList();
            var totalPages = Math.Max(1, (int)Math.Ceiling(matchingProducts.Count / (double)pageSize));
            page = Math.Clamp(page, 1, totalPages);

            var pageProducts = matchingProducts
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToList();

            ViewBag.CategoryId = categoryId;
            ViewBag.SortBy = sortBy;
            ViewBag.SortDirectory = sortDirectory;
            ViewBag.SearchTerm = searchTerm;
            ViewBag.CurrentPage = page;
            ViewBag.TotalPages = totalPages;

            if (Request.Headers.XRequestedWith == "XMLHttpRequest")
            {
                return PartialView("_ProductResults", pageProducts);
            }

            return View(pageProducts);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete([FromForm] int productId, int categoryId)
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

            return RedirectToAction(
                nameof(ShowProducts),
                new { categoryId = categoryId }
            );
        }

        [HttpGet]
        public async Task<IActionResult> Details([FromRoute] int? id)
        {
            if (id is null or <= 0)
            {
                return NotFound();
            }

            var categories = await categoryService.GetAllCategoriesAsync();

            var (Product, Category) = categories
                .SelectMany(category =>
                    (category.Products ?? []).Select(
                        product => (Product: product, Category: category)
                    )
                )
                .FirstOrDefault(item => item.Product.ProductId == id.Value);

            if (Product is null)
            {
                return NotFound();
            }

            var productViewModel = mapper.Map<ProductViewModel>(Product)
                ?? throw new WebException(UnableToMapProductServiceModelToProductViewModel);

            productViewModel.Category = mapper.Map<CategoryViewModel>(Category)
                ?? throw new WebException(UnableToMapCategoryServiceModelToCategoryViewModel);

            await this.FillViewBagWithCategriesCastedAsSelectItems();
            return View(productViewModel);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Details(
            [FromRoute] int id,
            [FromForm] ProductViewModel productModel,
            IFormFile[]? imageFiles)
        {
            if (id <= 0)
            {
                return NotFound();
            }

            productModel.ProductId = id;
            var existingProduct = await GetProductViewModel(id);
            if (existingProduct is null)
            {
                return NotFound();
            }

            var selectedImageFiles = imageFiles?.Where(file => file.Length > 0).ToArray() ?? [];
            if (selectedImageFiles.Length is > 0 and not 5)
            {
                this.ModelState.AddModelError(nameof(imageFiles), "Upload exact 5 pictures.");
            }

            if (selectedImageFiles.Length == 5 && !AreValidProductImages(selectedImageFiles))
            {
                this.ModelState.AddModelError(
                    nameof(imageFiles),
                    "Each picture shoud be JPEG, PNG or WEBP and up to 5 MB of memory."
                );
            }

            var categories = (await categoryService.GetAllCategoriesAsync()).ToList();
            var selectedCategory = categories.FirstOrDefault(category =>
                string.Equals(category.CategoryName, productModel.Category?.CategoryName, StringComparison.Ordinal));

            if (selectedCategory is null)
            {
                this.ModelState.AddModelError("Category.CategoryName", "Choose valid category name!");
            }

            if (!this.ModelState.IsValid)
            {
                productModel.ImageUrls = existingProduct.ImageUrls;
                productModel.Category = existingProduct.Category;
                await this.FillViewBagWithCategriesCastedAsSelectItems();
                return View(productModel);
            }

            productModel.Category = mapper.Map<CategoryViewModel>(selectedCategory!)
                ?? throw new WebException(UnableToMapCategoryServiceModelToCategoryViewModel);

            var uploadedImageUrls = new List<string>(selectedImageFiles.Length);
            var uploadedImagePaths = new List<string>(selectedImageFiles.Length);
            var replaceImages = selectedImageFiles.Length == 5;

            if (replaceImages)
            {
                try
                {
                    var imagesFolder = Path.Combine(environment.WebRootPath, "images", "products");
                    Directory.CreateDirectory(imagesFolder);

                    foreach (var imageFile in selectedImageFiles)
                    {
                        var extension = Path.GetExtension(imageFile.FileName).ToLowerInvariant();
                        var fileName = $"{Guid.NewGuid():N}{extension}";
                        var imagePath = Path.Combine(imagesFolder, fileName);
                        uploadedImagePaths.Add(imagePath);

                        await using var imageStream = System.IO.File.Create(imagePath);
                        await imageFile.CopyToAsync(imageStream);
                        uploadedImageUrls.Add($"/images/products/{fileName}");
                    }
                }
                catch (IOException)
                {
                    DeleteSavedImageFiles(uploadedImagePaths);
                    this.ModelState.AddModelError(nameof(imageFiles), PictureCannotBeSaved);
                    productModel.ImageUrls = existingProduct.ImageUrls;
                    await this.FillViewBagWithCategriesCastedAsSelectItems();
                    return View(productModel);
                }

                productModel.ImageUrls = uploadedImageUrls;
            }
            else
            {
                productModel.ImageUrls = existingProduct.ImageUrls;
            }

            var productServiceModel = mapper.Map<ProductServiceModel>(productModel)
                ?? throw new WebException(UnableToMapProductViewModelToProductServiceModel);

            IEnumerable<string> oldImageUrls;
            try
            {
                oldImageUrls = await productService.UpdateAsync(productServiceModel, replaceImages);
            }
            catch
            {
                DeleteSavedImageFiles(uploadedImagePaths);
                throw;
            }

            if (replaceImages)
            {
                var failedDeletes = DeleteLocalProductImages(oldImageUrls);
                if (failedDeletes > 0)
                {
                    this.TempData["ImageCleanupWarning"] =
                        $"Changes are saved, but {failedDeletes} old pictures cannot be removed from the server!";
                }
            }

            this.TempData["ProductUpdateSuccess"] = $"Product {productModel.ProductName} is updated successfully!";
            return RedirectToAction(nameof(Details), new { id });
        }

        #region Private Functionality

        private async Task<ProductViewModel?> GetProductViewModel(int productId)
        {
            var categories = await categoryService.GetAllCategoriesAsync();
            var productWithCategory = categories
                .SelectMany(category => (category.Products ?? [])
                    .Select(product => (Product: product, Category: category)))
                .FirstOrDefault(item => item.Product.ProductId == productId);

            if (productWithCategory.Product is null)
            {
                return null;
            }

            var productViewModel = mapper.Map<ProductViewModel>(productWithCategory.Product)
                ?? throw new WebException(UnableToMapProductServiceModelToProductViewModel);

            productViewModel.Category = mapper.Map<CategoryViewModel>(productWithCategory.Category)
                ?? throw new WebException(UnableToMapCategoryServiceModelToCategoryViewModel);

            return productViewModel;
        }

        private static bool AreValidProductImages(IEnumerable<IFormFile> imageFiles)
        {
            const long maxImageSize = 5 * 1024 * 1024;
            var allowedExtensions = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            {
                ".jpg", ".jpeg", ".png", ".webp"
            };
            var allowedContentTypes = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            {
                "image/jpeg", "image/png", "image/webp"
            };

            return imageFiles.All(file =>
                file.Length <= maxImageSize
                && allowedExtensions.Contains(Path.GetExtension(file.FileName))
                && allowedContentTypes.Contains(file.ContentType));
        }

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