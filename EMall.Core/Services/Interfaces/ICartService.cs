using EMall.Core.ServiceModels;
using EMall.Data.Repositories;

namespace EMall.Core.Services.Interfaces
{
    /// <summary>
    ///  Communicates with the <see cref="CartRepository"/> and serves
    ///  <see cref="CartController"/>
    /// </summary>
    public interface ICartService
    {
        /// <summary>
        ///  Retrieves all user specific shopping cart items from the database.
        /// </summary>
        /// <param name="ownerId">
        ///  The ID of the user.
        /// </param>
        /// <returns>
        /// <see cref="List{CartItemServiceModel}"/> for the specified user.
        /// </returns>
        Task<IEnumerable<CartItemServiceModel>> GetAllAsync(string ownerId);

        /// <summary>
        /// Adds a product to a cart asynchronously.
        /// </summary>
        /// <param name="ownerId">The identifier of the cart owner.</param>
        /// <param name="productId">The identifier of the product.</param>
        /// <param name="quantity">The quantity of the product to add.</param>
        /// <returns>A task that represents the asynchronous add operation.</returns>
        Task<bool> AddAsync(string ownerId, int productId, int quantity);

        /// <summary>
        /// Removes a product from an owner's cart.
        /// </summary>
        /// <param name="ownerId">The identifier of the owner.</param>
        /// <param name="productId">The identifier of the product.</param>
        /// <returns>A task that represents the asynchronous remove operation.</returns>
        Task RemoveAsync(string ownerId, int productId);

        /// <summary>
        /// Updates the quantity of a product in a cart.
        /// </summary>
        /// <param name="ownerId">The identifier of the cart owner.</param>
        /// <param name="productId">The identifier of the product.</param>
        /// <param name="quantity">The new product quantity.</param>
        /// <returns>A task that represents the asynchronous update operation.</returns>
        Task<bool> UpdateQuantityAsync(string ownerId, int productId, int quantity);

        /// <summary>
        /// Clears all items associated with the specified owner.
        /// </summary>
        /// <param name="ownerId">The identifier of the owner whose items are cleared.</param>
        /// <returns>A task that represents the asynchronous operation.</returns>
        Task ClearAsync(string ownerId);

        /// <summary>
        /// Merges the owner's cart with the logged-in user's cart.
        /// </summary>
        /// <param name="guesId">The identifier of the guest.</param>
        /// <param name="loggedInUserId">The identifier of the logged-in user.</param>
        /// <returns>A task that represents the asynchronous merge operation.</returns>
        Task MergeAsync(string guestId, string loggedInUserId);
    }
}