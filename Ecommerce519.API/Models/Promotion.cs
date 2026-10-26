using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace Ecommerce519.API.Models
{
    public class Promotion
    {
        public int Id { get; set; }
        public int ProductId { get; set; }
        [ValidateNever]
        public product Product { get; set; }

        //public string ApplicationUserId { get; set; }
        //public ApplicationUser ApplicationUser { get; set; }

        public DateTime PublishAt { get; set; } = DateTime.UtcNow;
        public DateTime ValidTo { get; set; }
        public bool IsValid { get; set; } = true;

        public string Code { get; set; }
        public decimal Discount { get; set; }
    }
}
