using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace Ecommerce519.API.DTOs.Request
{
    public class UpdatePromotionRequest
    {
        public int ProductId { get; set; }
        

        public DateTime PublishAt { get; set; } = DateTime.UtcNow;
        public DateTime ValidTo { get; set; }
        public bool IsValid { get; set; } = true;

        public string Code { get; set; }
        public decimal Discount { get; set; }
    }
}
