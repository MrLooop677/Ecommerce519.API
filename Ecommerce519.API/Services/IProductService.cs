using Ecommerce519.API.Dtos.Response;
using Ecommerce519.API.ViewModel;

namespace Ecommerce519.API.Services
{
    public interface IProductService
    {
        Task<(double totalPages, int currentPage, IEnumerable<ProductResponse> products)> GetFilteredProductsAsync(FilterProductRequest filterRequest, CancellationToken cancellationToken);
         Task<ProductDetailsResponse> GetProduct(int id, CancellationToken cancellationToken);

    }
}
