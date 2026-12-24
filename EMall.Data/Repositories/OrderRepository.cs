using EMall.Data.DatabaseContext;
using EMall.Data.EntityModels;
using EMall.Data.Exceptions;
using EMall.Data.Repositories.Base;
using EMall.Data.Repositories.Interfaces;
using Microsoft.EntityFrameworkCore;
using System.Data;
using static EMall.Data.EntityModels.Common.DbConstants.BaseRepositoryRelated;
using static EMall.Data.EntityModels.Common.DbConstants.OrderProductRelated;
using static EMall.Data.EntityModels.Common.DbConstants.OrderRelated;

namespace EMall.Data.Repositories
{
    /// <summary>
    ///  Provides CRUD operations for Order entity.
    /// </summary>
    public class OrderRepository(ApplicationDbContext dbContext)
        : RepositoryBase<Order>(dbContext),
          IOrderRepository
    {
        /// <summary>
        ///  Retrieves order from the database by its ID.
        /// </summary>
        /// <param name="id">
        ///  The ID of the order.
        /// </param>
        /// <returns>
        ///  The <see cref="Order"/> entity with the corresponding ID.
        /// </returns>
        public async Task<Order> FindOrderWithProductsByIdAsync(int id)
        {
            var order = await this
                .DbContext
                .Orders
                .AsNoTracking()
                .Include(order => order.OrderProducts!)
                .ThenInclude(orderProduct => orderProduct.Product!)
                .ThenInclude(product => product.Category)
                .SingleOrDefaultAsync(order => order.OrderId == id)
                ?? throw new DbException(NoSuchEntity);

            var orderProducts = this
                .DbContext
                .OrderProducts
                .Where((orderProduct) => orderProduct.OrderId == order.OrderId)
                .Include(orderProduct => orderProduct.Product)
                    .ThenInclude(product => product!.Images)
                .Include(orderProduct => orderProduct.Product)
                    .ThenInclude(product => product!.Category)
                .ToList() 
                ?? throw new DbException(NoSuchOrderOrProducts);

            order.OrderProducts = orderProducts;
            return order;
        }

        /// <summary>
        ///  Creates order with the products from the cart.
        /// </summary>
        /// <param name="cartOwnerId">The ID of the cart owner - guest or user</param>
        /// <param name="customerName">The name of the customer</param>
        /// <param name="customerEmail">The email of the customer</param>
        /// <param name="addressForShipping">Address for shipping</param>
        /// <param name="paymentMethod">Payment method</param>
        public async Task<int?> CreateFromCartAsync(
            string cartOwnerId,
            string customerName,
            string customerEmail,
            string addressForShipping,
            string paymentMethod
        ){
            await using var transaction = await this
                .DbContext
                .Database
                .BeginTransactionAsync(IsolationLevel.Serializable);

            var cartItems = await this.DbContext.CartItems
                .Include(cartItem => cartItem.Product)
                .Where(cartItem => cartItem.OwnerId == cartOwnerId)
                .ToListAsync();

            if (cartItems.Count == 0 || cartItems.Any(cartItem =>
                cartItem.Product is null
                || cartItem.Quantity < 1
                || cartItem.Quantity > cartItem.Product.StockQuantity))
            {
                return null;
            }

            foreach (var cartItem in cartItems)
            {
                cartItem.Product!.StockQuantity -= cartItem.Quantity;
            }

            var order = new Order
            {
                CustomerName = customerName,
                CustomerEmail = customerEmail,
                AddressForShipping = addressForShipping,
                PaymentMethod = paymentMethod,
                CreatedOn = DateTime.UtcNow,
                Status = "Processing",
                TotalPrice = cartItems.Sum(cartItem =>
                    Convert.ToDecimal(cartItem.Product!.Price) * cartItem.Quantity),
                OrderProducts = [.. cartItems.Select(cartItem => new OrderProduct
                {
                    ProductId = cartItem.ProductId,
                    Quantity = cartItem.Quantity
                })]
            };

            await this.DbContext.Orders.AddAsync(order);
            this.DbContext.CartItems.RemoveRange(cartItems);
            await this.DbContext.SaveChangesAsync();
            await transaction.CommitAsync();

            return order.OrderId;
        }

        /// <summary>
        ///  Updates existing order in database.
        /// </summary>
        /// <param name="newOrderData">
        ///  The <see cref="Order"/> entity with the new data.
        /// </param>
        /// <returns>
        ///  A <see cref="Task"/> that returns <see cref="bool"/> indicating the
        ///  result of UPDATE operation.
        /// </returns>
        public async Task<bool> UpdateOrderAsync(Order newOrderData)
        {
            if (newOrderData is null)
            {
                throw new DbException(UpdatingOrderDTOIsNull);
            }

            var existingOrder = await this.CurrentSet.FindAsync(newOrderData.OrderId) 
                ?? throw new DbException(NoOrderFromDb);

            existingOrder.CustomerName = newOrderData.CustomerName;
            existingOrder.CustomerEmail = newOrderData.CustomerEmail;
            existingOrder.CreatedOn = newOrderData.CreatedOn;
            existingOrder.AddressForShipping = newOrderData.AddressForShipping;
            existingOrder.Status = newOrderData.Status;

            _ = await this.DbContext.SaveChangesAsync(
                new CancellationTokenSource(
                    TimeSpan.FromMinutes(5) //=> If after 5 minutes still cannot save.
                ).Token
            );

            return true;
        }
    }
}