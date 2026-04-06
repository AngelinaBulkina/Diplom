using System.ComponentModel.DataAnnotations;

namespace PetShop.Models
{
    public class CartItem
    {
        [Key]
        public int CartItemID { get; set; }

        public int ProductID { get; set; }
        public string ProductName { get; set; } = string.Empty;
        public decimal Price { get; set; }
        public int Quantity { get; set; }
        public string? ImageBase64 { get; set; }

        public decimal TotalPrice => Price * Quantity;
    }
}