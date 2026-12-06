using EMall.ViewModels;

namespace EMall.Areas.Administration.ViewModels.OrderProduct
{
    public class OrderProductViewModel
    {
        public int OrderId { get; set; }
        public int ProductId { get; set; }
        public int Quantity { get; set; } = 1;
        public ProductViewModel? Product { get; set; }
    }
}