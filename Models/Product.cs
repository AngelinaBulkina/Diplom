using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace PetShop.Models
{
    public class Product
    {
        [Key]
        public int ProductID { get; set; }

        [Required(ErrorMessage = "Название товара обязательно")]
        [Display(Name = "Название товара")]
        public string Name { get; set; } = string.Empty;

        [Display(Name = "Описание")]
        public string Description { get; set; } = string.Empty;

        [Required(ErrorMessage = "Цена обязательна")]
        [Range(0.01, 100000, ErrorMessage = "Цена должна быть больше 0")]
        [Display(Name = "Цена")]
        [Column(TypeName = "decimal(18,2)")]
        public decimal Price { get; set; }

        [Display(Name = "Закупочная цена")]
        [Column(TypeName = "decimal(18,2)")]
        public decimal PurchasePrice { get; set; }

        [Display(Name = "Количество на складе")]
        [Range(0, 1000, ErrorMessage = "Количество должно быть от 0 до 1000")]
        public int StockQuantity { get; set; }

        [Display(Name = "Фото")]
        public byte[]? Photo { get; set; }

        [Display(Name = "Категория")]
        public int CategoryID { get; set; }

        [Display(Name = "Для животного")]
        public string AnimalType { get; set; } = "Собака";

        [Display(Name = "Бренд")]
        public string Brand { get; set; } = string.Empty;



        // Навигационные свойства
        public virtual Category? Category { get; set; }
        public virtual ICollection<OrderItem> OrderItems { get; set; } = new List<OrderItem>();

        [NotMapped]
        public string? PhotoBase64 => Photo != null ? Convert.ToBase64String(Photo) : null;
    }
}