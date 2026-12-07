using AutoMapper;
using EMall.Core.Exceptions;
using EMall.Core.ServiceModels;
using EMall.Core.Services.Interfaces;
using EMall.Data.EntityModels;
using EMall.Data.Repositories.Interfaces;
using static EMall.Core.Common.ServiceConstants.CategoryRelated;

namespace EMall.Core.Services
{
    /// <summary>
    ///  Communicates with CategoryRepository(Data layer) and 
    ///  serves CategoryController(WebMVC layer).
    /// </summary>
    public class CategoryService(ICategoryRepository repository, IMapper autoMapper) : ICategoryService
    {
        /// <summary>
        ///  Retrieves all the categories from the database.
        /// </summary>
        /// <returns>
        ///  <see cref="IEnumerable{CategoryServiceOutputModel}"/> with the categories
        ///  mapped to service output models.
        /// </returns>
        public async Task<IEnumerable<CategoryServiceModel>> GetAllCategoriesAsync()
        {
            var categoryEntities = await repository.GetAllCategoriesAsync();
            var categories = new List<Category>();
            await foreach (var category in categoryEntities)
            {
                categories.Add(category);
            }

            IEnumerable<CategoryServiceModel> categoryServiceModels
                = autoMapper.Map<IEnumerable<CategoryServiceModel>>(categories)
                  ?? throw new ServiceException(UnableToMapCategoryToCategoryServiceOutputModel);

            return categoryServiceModels;
        }

        /// <summary>
        ///  Finds category by name.
        /// </summary>
        /// <param name="name">The name of category.</param>
        /// <returns>
        ///  The <see cref="CategoryServiceModel"/> with the corresponding name.
        /// </returns>
        public async Task<CategoryServiceModel> FindByName(string name)
        {
            if (string.IsNullOrWhiteSpace(name))
            {
                throw new ServiceException(CategoryNameShouldNotBeNullOrWhiteSpace);
            }

            var categoryEntity = await repository.FindByName(name);

            var categoryServiceModel = autoMapper.Map<CategoryServiceModel>(categoryEntity)
             ?? throw new ServiceException(UnableToMapCategoryToCategoryServiceModel);

            return categoryServiceModel;
        }
    }
}