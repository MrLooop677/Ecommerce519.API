using Ecommerce519.API.Dtos.Response;

namespace Ecommerce519.API.DTOs.Response
{
    public class ProductDetailsResponse
    {
        public ProductResponse Product { get; set; }
        public IEnumerable<ProductResponse> RelatedProducts { get; set; }
    }
}
