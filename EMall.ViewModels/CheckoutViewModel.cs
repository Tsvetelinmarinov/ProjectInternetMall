using System.ComponentModel.DataAnnotations;

namespace EMall.ViewModels
{
    public class CheckoutViewModel
    {
        [Required(ErrorMessage = "The name of the customer is required.")]
        [StringLength(
            100, 
            MinimumLength = 2, 
            ErrorMessage = "The name of the customer should be between 2 and 100 characters.")
        ]
        public string CustomerName { get; set; } = string.Empty;

        [Required(ErrorMessage = "The email address is required.")]
        [EmailAddress(ErrorMessage = "Invalid email address.")]
        public string CustomerEmail { get; set; } = string.Empty;

        [Required(ErrorMessage = "The address for shipping is required.")]
        [StringLength(500,
            MinimumLength = 5, 
            ErrorMessage = "Address should be betwenn 5 and 500 characters.")
        ]
        public string AddressForShipping { get; set; } = string.Empty;

        [Required(ErrorMessage = "Payment method is required.")]
        public string PaymentMethod { get; set; } = string.Empty;

        public List<CartItemViewModel> CartItems { get; set; } = [];
    }
}
