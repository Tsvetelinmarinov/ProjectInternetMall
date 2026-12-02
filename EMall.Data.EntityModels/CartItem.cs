using System.ComponentModel.DataAnnotations;

namespace EMall.Data.EntityModels
{
    public class CartItem
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public required string OwnerId { get; set; }

        public int ProductId { get; set; }
        
        public virtual Product? Product { get; set; }

        [Range(1, 100)]
        public int Quantity { get; set; }

        public DateTime UpdatedAt { get; set; }
            = DateTime.Now;
    }
}
