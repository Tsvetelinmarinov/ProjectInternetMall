using AutoMapper;
using EMall.Core.Exceptions;
using EMall.Core.ServiceModels;
using EMall.Core.Services.Interfaces;
using EMall.Data.EntityModels;
using EMall.Data.Repositories.Interfaces;
using static EMall.Core.Common.ServiceConstants.CartItemRelated;

namespace EMall.Core.Services
{
    /// <summary>
    ///  Communicates with the <see cref="CartRepository"/> and serves
    ///  <see cref="CartController"/>
    /// </summary>
    public class CartService(ICartRepository cartRepository, IMapper autoMapper) : ICartService
    {
        #region Private Fields

        // CartItems repository.
        private readonly ICartRepository _cartRepository = cartRepository;

        // AutoMapper for mapping CartItem -> CartItemServiceModel.
        private readonly IMapper _autoMapper = autoMapper;

        #endregion


        /// <summary>
        ///  Retrieves all user specific shopping cart items from the database.
        /// </summary>
        /// <param name="ownerId">
        ///  The ID of the user.
        /// </param>
        /// <returns>
        /// <see cref="List{CartItemServiceModel}"/> for the specified user.
        /// </returns>
        public async Task<IEnumerable<CartItemServiceModel>> GetAllAsync(string ownerId)
        {
            if (ownerId is null)
            {
                throw new ServiceException(NullOwnerId);
            }

            var items = await this._cartRepository.GetAllAsync(ownerId)
                ?? throw new ServiceException(NoItemsForSpecifiedUser);

            var itemServiceModels
                = this._autoMapper.Map<IEnumerable<CartItemServiceModel>>(items)
                 ?? throw new ServiceException(UnableToMapCartItemToCartItemServiceModel);

            return itemServiceModels;
        }

        /// <summary>
        /// Adds a product to a cart asynchronously.
        /// </summary>
        /// <param name="ownerId">The identifier of the cart owner.</param>
        /// <param name="productId">The identifier of the product.</param>
        /// <param name="quantity">The quantity of the product to add.</param>
        /// <returns>A task that represents the asynchronous add operation.</returns>
        public async Task<bool> AddAsync(string ownerId, int productId, int quantity)
        {
            if (ownerId is null)
            {
                throw new ServiceException(NullOwnerId);
            }

            if (productId <= 0)
            {
                throw new ServiceException(InvalidProductId);
            }

            if (quantity is < 1 or > 100)
            {
                throw new ServiceException(InvalidQuantity);
            }

            return await this._cartRepository.AddAsync(ownerId, productId, quantity);
        }

        /// <summary>
        /// Removes a product from an owner's cart.
        /// </summary>
        /// <param name="ownerId">The identifier of the owner.</param>
        /// <param name="productId">The identifier of the product.</param>
        /// <returns>A task that represents the asynchronous remove operation.</returns>
        public async Task RemoveAsync(string ownerId, int productId)
        {
            if (ownerId is null)
            {
                throw new ServiceException(NullOwnerId);
            }

            if (productId <= 0)
            {
                throw new ServiceException(InvalidProductId);
            }

            await this._cartRepository.RemoveAsync(ownerId, productId);
        }

        /// <summary>
        /// Updates the quantity of a product in a cart.
        /// </summary>
        /// <param name="ownerId">The identifier of the cart owner.</param>
        /// <param name="productId">The identifier of the product.</param>
        /// <param name="quantity">The new product quantity.</param>
        /// <returns>A task that represents the asynchronous update operation.</returns>
        public async Task<bool> UpdateQuantityAsync(string ownerId, int productId, int quantity)
        {
            if (ownerId is null)
            {
                throw new ServiceException(NullOwnerId);
            }

            if (productId <= 0)
            {
                throw new ServiceException(InvalidProductId);
            }

            if (quantity is < 1 or > 100)
            {
                throw new ServiceException(InvalidQuantity);
            }

            return await this._cartRepository.UpdateQuantityAsync(ownerId, productId, quantity);
        }

        /// <summary>
        /// Clears all items associated with the specified owner.
        /// </summary>
        /// <param name="ownerId">The identifier of the owner whose items are cleared.</param>
        /// <returns>A task that represents the asynchronous operation.</returns>
        public async Task ClearAsync(string ownerId)
        {
            if (ownerId is null)
            {
                throw new ServiceException(NullOwnerId);
            }

            await this._cartRepository.ClearAsync(ownerId);
        }

        /// <summary>
        /// Merges the owner's cart with the logged-in user's cart.
        /// </summary>
        /// <param name="guesId">The identifier of the guest.</param>
        /// <param name="loggedInUserId">The identifier of the logged-in user.</param>
        /// <returns>A task that represents the asynchronous merge operation.</returns>
        public async Task MergeAsync(string guestId, string loggedInUserId)
        {
            if (guestId is null)
            {
                throw new ServiceException(NullGuestId);
            }

            if (loggedInUserId is null)
            {
                throw new ServiceException(NullUserId);
            }

            await this._cartRepository.MergeAsync(guestId, loggedInUserId);
        }
    }
}