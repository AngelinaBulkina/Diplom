using System.ComponentModel.DataAnnotations;

namespace PetShop.Models
{
    /// <summary>
    /// Модель для личного кабинета пользователя
    /// </summary>
    public class ProfileViewModel
    {
        public int UserId { get; set; }

        [Required(ErrorMessage = "ФИО обязательно")]
        [Display(Name = "ФИО")]
        public string FullName { get; set; } = string.Empty;

        [Required(ErrorMessage = "Email обязателен")]
        [EmailAddress(ErrorMessage = "Некорректный формат Email")]
        [Display(Name = "Email")]
        public string Email { get; set; } = string.Empty;

        [Required(ErrorMessage = "Телефон обязателен")]
        [Phone(ErrorMessage = "Некорректный формат телефона")]
        [Display(Name = "Телефон")]
        public string Phone { get; set; } = string.Empty;

        [Display(Name = "Адрес доставки")]
        public string Address { get; set; } = string.Empty;

        [Display(Name = "Дата регистрации")]
        public DateTime RegistrationDate { get; set; }

        // Для отображения количества заказов
        public int OrdersCount { get; set; }

        // Для отображения общей суммы покупок
        public decimal TotalSpent { get; set; }
    }
}