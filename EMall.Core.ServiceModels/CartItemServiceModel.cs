using EMall.Data.EntityModels;

namespace EMall.Core.ServiceModels
{
    public class CartItemServiceModel
    {
        public int Id { get; set; }
        public required string OwnerId { get; set; }
        public int ProductId { get; set; }
        public virtual Product? Product { get; set; }
        public int Quantity { get; set; }
    }
}