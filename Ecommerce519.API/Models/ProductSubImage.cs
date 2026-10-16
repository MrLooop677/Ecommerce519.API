using Microsoft.EntityFrameworkCore;

namespace Ecommerce519.API.Models
{
    //[PrimaryKey(nameof(ProductId), nameof(Img))]
    public class ProductSubImage
    {
        public int ProductId { get; set; }
        public Product Product { get; } = null!;
        public string Img { get; set; } = string.Empty;
    }
}
