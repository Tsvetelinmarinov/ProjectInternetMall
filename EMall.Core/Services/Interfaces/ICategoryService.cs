using EMall.Core.ServiceModels;

namespace EMall.Core.Services.Interfaces
{
    /// <summary>
    ///  Communicates with CategoryRepository(Data layer) and 
    ///  serves CategoryController(WebMVC layer).
    /// </summary>
    public interface ICategoryService
    {
        /// <summary>
        ///  Retrieves all the categories from the database.
        /// </summary>
        /// <returns>
        ///  <see cref="IEnumerable{CategoryServiceOutputModel}"/> with the categories
        ///  mapped to service output models.
        /// </returns>
        Task<IEnumerable<CategoryServiceModel>> GetAllCategoriesAsync();

        /// <summary>
        ///  Finds category by name.
        /// </summary>
        /// <param name="name">The name of category.</param>
        /// <returns>
        ///  The <see cref="CategoryServiceModel"/> with the corresponding name.
        /// </returns>
        Task<CategoryServiceModel> FindByName(string name);
    }
}