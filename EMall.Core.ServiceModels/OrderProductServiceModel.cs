namespace EMall.Core.ServiceModels
{
    public class OrderProductServiceModel
    {
        public int OrderId { get; set; }
        public int ProductId { get; set; }
        public int Quantity { get; set; } = 1;
        public ProductServiceModel? Product { get; set; }
    }
}