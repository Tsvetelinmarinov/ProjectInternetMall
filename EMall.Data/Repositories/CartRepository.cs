using EMall.Data.DatabaseContext;
using EMall.Data.EntityModels;
using EMall.Data.Exceptions;
using EMall.Data.Repositories.Interfaces;
using Microsoft.EntityFrameworkCore;
using System.Data;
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
        public async Task<bool> AddAsync(string ownerId, int productId, int quantity)
        {
            await using var transaction = await this._db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
            var product = await this._db.Products.SingleOrDefaultAsync(item => item.ProductId == productId);
            if (product is null)
            {
                return false;
            }

            var cartItem = await this._db.CartItems
                .FirstOrDefaultAsync(item => item.OwnerId == ownerId && item.ProductId == productId);
            var requestedQuantity = (cartItem?.Quantity ?? 0) + quantity;
            if (requestedQuantity > product.StockQuantity)
            {
                return false;
            }

            if (cartItem is null)
            {
                await this._db.CartItems.AddAsync(new()
                {
                    OwnerId = ownerId,
                    ProductId = productId,
                    Quantity = quantity
                });
            }
            else
            {
                cartItem.Quantity = requestedQuantity;
                cartItem.UpdatedAt = DateTime.Now;
            }

            await this._db.SaveChangesAsync();
            await transaction.CommitAsync();
            return true;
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
                .FirstOrDefaultAsync(item => item.OwnerId == ownerId && item.ProductId == productId)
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
        public async Task<bool> UpdateQuantityAsync(string ownerId, int productId, int quantity)
        {
            await using var transaction = await this._db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
            var cartItem = await this._db.CartItems
                .FirstOrDefaultAsync(item => item.OwnerId == ownerId && item.ProductId == productId)
                ?? throw new DbException(NoSuchItem);
            var product = await this._db.Products.SingleOrDefaultAsync(item => item.ProductId == productId);

            if (product is null || quantity > product.StockQuantity)
            {
                return false;
            }

            cartItem.Quantity = quantity;
            cartItem.UpdatedAt = DateTime.Now;
            await this._db.SaveChangesAsync();
            await transaction.CommitAsync();
            return true;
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
            var guestItems = await this._db.CartItems
                .Include(item => item.Product)
                .Where(item => item.OwnerId == guestId)
                .ToListAsync();
            var userItems = await this._db.CartItems
                .Include(item => item.Product)
                .Where(item => item.OwnerId == loggedInUserId)
                .ToListAsync();

            foreach (var guestItem in guestItems)
            {
                // Check if the current user has the item already in the cart when login.
                var existing 
                    = userItems.FirstOrDefault((userItem) => userItem.ProductId == guestItem.ProductId);

                // If he had the item as guest, but do not have it now as logged-in, transmit
                // the item to the cart of the logged-in user.
                var availableQuantity = guestItem.Product?.StockQuantity ?? 0;
                if (existing is null)
                {
                    if (availableQuantity == 0)
                    {
                        this._db.CartItems.Remove(guestItem);
                        continue;
                    }

                    guestItem.Quantity = Math.Min(guestItem.Quantity, Math.Min(100, availableQuantity));
                    guestItem.OwnerId = loggedInUserId;
                }
                else if (availableQuantity == 0)
                {
                    this._db.CartItems.Remove(guestItem);
                }
                else
                {
                    existing.Quantity = Math.Min(
                        Math.Min(100, availableQuantity),
                        existing.Quantity + guestItem.Quantity
                    );
                    existing.UpdatedAt = DateTime.Now;
                    this._db.CartItems.Remove(guestItem);
                }
            }

            _ = await this._db.SaveChangesAsync();
        }
    }
}