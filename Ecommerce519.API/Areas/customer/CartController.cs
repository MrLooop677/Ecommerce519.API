using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Stripe.Checkout;

namespace Ecommerce519.API.Areas.customer
{
    [Route("api/[area]/[controller]")]
    [ApiController]
    public class CartController : ControllerBase
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly IRepository<Cart> _cartRepository;
        private readonly IRepository<Promotion> _promotionRepository;
        private readonly IRepository<Product> _productRepository;
        private readonly ICartService _cartService;

        public CartController(UserManager<ApplicationUser> userManager, IRepository<Cart> cartRepository, IRepository<Promotion> promotionRepository, IRepository<Product> productRepository, ICartService cartService)
        {
            _userManager = userManager;
            _cartRepository = cartRepository;
            _promotionRepository = promotionRepository;
            _productRepository = productRepository;
            _cartService = cartService;
        }

        [HttpGet("/getCarts")]
        public async Task<IActionResult> getCart(string code,
     CancellationToken cancellationToken)
        {
            var user = await _userManager.GetUserAsync(User);

            if (user is null)
                return NotFound();

            var (cart, error) = await _cartService.GetUserCartAsync(user.Id,code, cancellationToken);

            if (error is not null)
            {
                return BadRequest(new {
                    msg = error.Description,
                    code = error.Code
                });
            }

            return Ok(new {
                msg = "Cart retrieved successfully",
                cart
            });
        }

        [HttpPost("/addToCart")]
        public async Task<IActionResult> AddToCart(int count, int productId, CancellationToken cancellationToken)
        {
            var user = await _userManager.GetUserAsync(User);

            if (user is null)
                return NotFound();
            var cartItem = await _cartService.AddToCartAsync(user.Id, count, productId, cancellationToken);

            if (cartItem == null)
            {
                return BadRequest(new { msg = "Product not found or could not be added to cart." });
            }

            return Ok(new
            {
                msg = "Product added to cart successfully",
                cartItem = cartItem
            });
        }
        }
}
