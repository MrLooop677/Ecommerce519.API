using Microsoft.AspNetCore.Mvc;

namespace Ecommerce519.API.Services
{
    public interface ICartService
    {
        Task<(IEnumerable<Cart> Cart, ErrorModelResponse Error)> GetUserCartAsync(string userId, string code, CancellationToken cancellationToken);
        Task<Cart?> AddToCartAsync(string userId, int count, int productId, CancellationToken cancellationToken);
    }
}
