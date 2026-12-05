using EMall.Data.DatabaseContext;
using EMall.Data.EntityModels;
using EMall.Data.Exceptions;
using EMall.Data.Repositories.Interfaces;
using Microsoft.EntityFrameworkCore;
using static EMall.Data.EntityModels.Common.DbConstants.CartItemRelated;

namespace EMall.Data.Repositories
{
    /// <summary>
    ///  Communicates with the database for the shopping cart related data
    ///  and serves CartService.
    /// </summary>
    public class CartRepository(ApplicationDbContext dbContext) : ICartRepository
    {
        // DbContext instance.
        private readonly ApplicationDbContext _db = dbContext;


        /// <summary>
        ///  Retrieves all user specific shopping cart items from the database.
        /// </summary>
        /// <param name="ownerId">
        ///  The ID of the user.
        /// </param>
        /// <returns>
        /// <see cref="List{CartItem}"/> for the specified user.
        /// </returns>
        public async Task<IEnumerable<CartItem>> GetAllAsync(string ownerId)
            => this._db
                .CartItems
                .Include((cartItem) => cartItem.Product)
                .Where((cartItem) => cartItem.OwnerId == ownerId)
                .AsNoTracking()
                ?? throw new DbException(NoItemsForSpecifiedUser);
        
        /// <summary>
        /// Adds a product to a cart asynchronously.
        /// </summary>
        /// <param name="ownerId">The identifier of the cart owner.</param>
        /// <param name="productId">The identifier of the product.</param>
        /// <param name="quantity">The quantity of the product to add.</param>
        /// <returns>A task that represents the asynchronous add operation.</returns>
        public async Task AddAsync(string ownerId, int productId, int quantity)
        {
            var cartItem = await this._db
                .CartItems
                .AsNoTracking()
                .FirstOrDefaultAsync((item) => item.OwnerId == ownerId && item.ProductId == productId);

            if (cartItem is null)
            {
                await this._db
                .CartItems
                .AddAsync(new()
                {
                    OwnerId = ownerId,
                    ProductId = productId,
                    Quantity = quantity
                });
            }
            else
            {
                cartItem.Quantity = quantity;
                cartItem.UpdatedAt = DateTime.Now;
            }

            await this._db.SaveChangesAsync();
        }

        /// <summary>
        /// Removes a product from an owner's cart.
        /// </summary>
        /// <param name="ownerId">The identifier of the owner.</param>
        /// <param name="productId">The identifier of the product.</param>
        /// <returns>A task that represents the asynchronous remove operation.</returns>
        public async Task RemoveAsync(string ownerId, int productId)
        {
            var cartItem = await this._db
                .CartItems
                .FindAsync([ownerId, productId])
                ?? throw new DbException(NoSuchItem);

            _ = this._db.Remove(cartItem);
            _ = await this._db.SaveChangesAsync();
        }

        /// <summary>
        /// Updates the quantity of a product in a cart.
        /// </summary>
        /// <param name="ownerId">The identifier of the cart owner.</param>
        /// <param name="productId">The identifier of the product.</param>
        /// <param name="quantity">The new product quantity.</param>
        /// <returns>A task that represents the asynchronous update operation.</returns>
        public async Task UpdateQuantityAsync(string ownerId, int productId, int quantity)
        {
            var cartItem = await this._db
                .CartItems
                .FindAsync([ownerId, productId])
                ?? throw new DbException(NoSuchItem);

            if (quantity < 0) //=> so we are removing items from the cart..
            {
                _ = this._db.CartItems.Remove(cartItem);
            }

            cartItem.Quantity = quantity;
            _ = await this._db.SaveChangesAsync();
        }

        /// <summary>
        /// Clears all items associated with the specified owner.
        /// </summary>
        /// <param name="ownerId">The identifier of the owner whose items are cleared.</param>
        /// <returns>A task that represents the asynchronous operation.</returns>
        public async Task ClearAsync(string ownerId)
        {
            var cartItemForCurrentUser = await this._db
                .CartItems
                .Where((cartItem) => cartItem.OwnerId == ownerId)
                .AsNoTracking()
                .ToListAsync()
                ?? throw new DbException(NoItemsForSpecifiedUser);

            this._db
                .CartItems
                .RemoveRange(cartItemForCurrentUser);

            _ = await this._db.SaveChangesAsync();
        }

        /// <summary>
        /// Merges the guest's cart with the logged-in user's cart.
        /// The logged-in user is the guest, after the login.
        /// </summary>
        /// <param name="guesId">The identifier of the guest.</param>
        /// <param name="loggedInUserId">The identifier of the logged-in user.</param>
        /// <returns>A task that represents the asynchronous merge operation.</returns>
        public async Task MergeAsync(string guestId, string loggedInUserId)
        {
            // Get all items of the guest.
            var guestItems = await this._db
               .CartItems
               .Where((item) => item.OwnerId == guestId)
               .AsNoTracking()
               .ToListAsync()
               ?? throw new DbException(NoItemsForSpecifiedUser);

            // Get all items of the user.
            var userItems = await this._db
                .CartItems
                .Where((item) => item.OwnerId == loggedInUserId)
                .AsNoTracking()
                .ToListAsync()
                ?? throw new DbException(NoItemsForSpecifiedUser);

            foreach (var guestItem in guestItems)
            {
                // Check if the current user has the item already in the cart when login.
                var existing 
                    = userItems.FirstOrDefault((userItem) => userItem.ProductId == guestItem.ProductId);

                // If he had the item as guest, but do not have it now as logged-in, transmit
                // the item to the cart of the logged-in user.
                if (existing is null)
                {
                    guestItem.OwnerId = loggedInUserId;
                }
                else //=> If the logged-in user contains the item already in the cart,
                    // increment the qunatity(with that of the guest`s item), update the
                   // last modified date and remove the guest item to preven duplicating.
                {
                    existing.Quantity += guestItem.Quantity;
                    existing.UpdatedAt = DateTime.Now;
                    _ = this._db.Remove(guestItem);
                }
            }

            _ = await this._db.SaveChangesAsync();
        }
    }
}