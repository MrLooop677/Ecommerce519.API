namespace Ecommerce519.API.DTOs.Request
{
    public class UpdateProductRequest
    {
       
        public string Name { get; set; } = string.Empty;
        public string? Description { get; set; }
        public bool Status { get; set; }
        public decimal Price { get; set; }
        public decimal Discount { get; set; }
        public int Quantity { get; set; }
        public int CategoryId { get; set; }
        public int BrandId { get; set; }
        public IFormFile? image { get; set; } = default;
        public List<IFormFile>? subImages { get; set; }
        public List<string>? colors { get; set; }
    }
}
