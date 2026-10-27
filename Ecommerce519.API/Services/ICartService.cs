using Ecommerce519.API.Dtos.Response;
using Microsoft.AspNetCore.Mvc;

namespace Ecommerce519.API.Services
{
    public interface ICartService
    {
        Task<(IEnumerable<Cart> Cart, ErrorModelResponse Error)> GetUserCartAsync(string userId, string code, CancellationToken cancellationToken);
        Task<Cart?> AddToCartAsync(string userId, int count, int productId, CancellationToken cancellationToken);
        Task<Cart?> IncreamentProduct(string userId, int productId, CancellationToken cancellationToken);
        Task<Cart?> DecreamentProduct(string userId, int productId, CancellationToken cancellationToken);
        Task<bool> DeleteCartItemAsync(string userId, int productId, CancellationToken cancellationToken);
        Task<string?> CreateStripeCheckoutSessionAsync(string userId, string scheme, string host, CancellationToken cancellationToken);
    }
}
