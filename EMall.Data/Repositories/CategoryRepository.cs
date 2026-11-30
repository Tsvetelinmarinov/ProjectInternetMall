using EMall.Data.DatabaseContext;
using EMall.Data.EntityModels;
using EMall.Data.Exceptions;
using EMall.Data.Repositories.Interfaces;

using Microsoft.EntityFrameworkCore;

using static EMall.Data.EntityModels.Common.DbConstants.CategoryRelated;

namespace EMall.Data.Repositories
{
    /// <summary>
    ///  Provides CRUD operations for entity Category.
    /// </summary>
    public class CategoryRepository(ApplicationDbContext database) : ICategoryRepository
    {
        /// <summary>
        ///  Retrieves all categories from the database.
        /// </summary>
        /// <returns>
        ///  <see cref="IEnumerable{Category}"/> with all categories.
        /// </returns>
        public async Task<IAsyncEnumerable<Category>> GetAllCategoriesAsync() 
        {
            return database
                .Categories
                .Include(category => category.Products!)
                .ThenInclude(product => product.Images)
                .AsNoTrackingWithIdentityResolution()
                .AsAsyncEnumerable()
                 ?? throw new DbException(NoCategoriesFromDb);
        }

        /// <summary>
        ///  Finds category by name.
        /// </summary>
        /// <param name="name">The name of category.</param>
        /// <returns>
        ///  The <see cref="Category"/> entity with the corresponding name.
        /// </returns>
        public async Task<Category> FindByName(string name)
        {
            var categoryEntity = await database
                .Categories
                .AsNoTracking()
                .Include(category => category.Products)
                    .ThenInclude(product => product.Images)
                .FirstOrDefaultAsync(category => category.CategoryName == name)
                ?? throw new DbException(NoSuchCategoryWithThatName);

            return categoryEntity;
        }
    }
}