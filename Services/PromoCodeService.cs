using Microsoft.EntityFrameworkCore;
using PetShop.Data;
using PetShop.Models;

namespace PetShop.Services
{
    public class PromoCodeService
    {
        private readonly PetShopDbContext _context;

        public PromoCodeService(PetShopDbContext context)
        {
            _context = context;
        }

        /// <summary>
        /// Проверка промокода и получение скидки
        /// </summary>
        public async Task<PromoCodeValidationResult> ValidatePromoCodeAsync(string code)
        {
            if (string.IsNullOrWhiteSpace(code))
            {
                return new PromoCodeValidationResult
                {
                    IsValid = false,
                    Message = "Введите промокод"
                };
            }

            var promoCode = await _context.PromoCodes
                .FirstOrDefaultAsync(p => p.Code.ToUpper() == code.ToUpper() && p.IsActive);

            if (promoCode == null)
            {
                return new PromoCodeValidationResult
                {
                    IsValid = false,
                    Message = "Промокод не найден"
                };
            }

            return new PromoCodeValidationResult
            {
                IsValid = true,
                PromoCodeId = promoCode.Id,
                DiscountPercent = promoCode.DiscountPercent,
                Message = $"Промокод применён! Скидка {promoCode.DiscountPercent}%"
            };
        }
    }

    public class PromoCodeValidationResult
    {
        public bool IsValid { get; set; }
        public int? PromoCodeId { get; set; }
        public decimal DiscountPercent { get; set; }
        public string Message { get; set; } = string.Empty;
    }
}