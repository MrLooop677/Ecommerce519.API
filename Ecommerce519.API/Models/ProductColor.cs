using Microsoft.EntityFrameworkCore;

namespace Ecommerce519.API.Models
{
    //[PrimaryKey(nameof(ProductId), nameof(Color))]
    public class ProductColor
    {
        public int ProductId { get; set; }
        public product Product { get; } = null!;
        public string Color { get; set; } = string.Empty;
    }
}
