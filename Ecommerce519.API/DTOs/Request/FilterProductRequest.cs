namespace Ecommerce519.API.ViewModel
{
    public record FilterProductRequest(

       string? name,decimal? minPrice, decimal? maxPrice,int? categoryId,int? brandId, bool isHot, bool lessQuantity, double pageSize=5, int page=1
    );
}
