namespace EMall.Core.ServiceModels
{
    public class OrderServiceModel
    {
        public int OrderId { get; set; }
        public string CustomerName { get; set; } = string.Empty;
        public string CustomerEmail { get; set; } = string.Empty;
        public string AddressForShipping { get; set; } = string.Empty;
        public string PaymentMethod { get; set; } = "unknown";

        // The status here will be string from that moment.
        public string Status { get; set; } = null!;
        public DateTime CreatedOn { get; set; }
        public decimal TotalPrice { get; set; }
        public List<OrderProductServiceModel>? Products { get; set; }
    }
}