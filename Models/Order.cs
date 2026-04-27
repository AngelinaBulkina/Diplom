using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace PetShop.Models
{
    public class Order
    {
        [Key]
        public int OrderID { get; set; }

        public int UserID { get; set; }

        [Required(ErrorMessage = "Дата заказа обязательна")]
        [Display(Name = "Дата заказа")]
        public DateTime OrderDate { get; set; }

        [Display(Name = "Общая стоимость")]
        [Column(TypeName = "decimal(18,2)")]
        public decimal TotalAmount { get; set; }

        [Display(Name = "Статус")]
        public string Status { get; set; } = "Принят";

        [Required(ErrorMessage = "Адрес доставки обязателен")]
        [Display(Name = "Адрес доставки")]
        public string ShippingAddress { get; set; } = string.Empty;

        [Display(Name = "Стоимость доставки")]
        [Column(TypeName = "decimal(18,2)")]
        public decimal DeliveryCost { get; set; }

        [Display(Name = "Стоимость упаковки")]
        [Column(TypeName = "decimal(18,2)")]
        public decimal PackagingCost { get; set; }

        // Навигационные свойства
        public virtual User? User { get; set; }
        public virtual ICollection<OrderItem> OrderItems { get; set; } = new List<OrderItem>();

        // Промокод и скидка
        [Column(TypeName = "decimal(18,2)")]
        public decimal DiscountAmount { get; set; }

        public int? PromoCodeId { get; set; }

        [ForeignKey("PromoCodeId")]
        public virtual PromoCode? PromoCode { get; set; }
    }
}