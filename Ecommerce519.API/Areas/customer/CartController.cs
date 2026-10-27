using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Stripe.Checkout;
using System.Security.Claims;

namespace Ecommerce519.API.Areas.customer
{

    [Authorize]
    [Area("customer")]
    [Route("api/[Area]/[controller]")]
    [ApiController]
    public class CartController : ControllerBase
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly IRepository<Cart> _cartRepository;
        private readonly IRepository<Promotion> _promotionRepository;
        private readonly IRepository<product> _productRepository;
        private readonly ICartService _cartService;

        public CartController(UserManager<ApplicationUser> userManager, IRepository<Cart> cartRepository, IRepository<Promotion> promotionRepository, IRepository<product> productRepository, ICartService cartService)
        {
            _userManager = userManager;
            _cartRepository = cartRepository;
            _promotionRepository = promotionRepository;
            _productRepository = productRepository;
            _cartService = cartService;
        }

        [HttpGet("getCarts")]
        public async Task<IActionResult> getCart(string code,
     CancellationToken cancellationToken)
        {
            var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (userId is null) return NotFound();
            var user = await _userManager.FindByIdAsync(userId);

            if (user is null)
                return NotFound();

            var (cart, error) = await _cartService.GetUserCartAsync(user.Id, code, cancellationToken);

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

        [HttpPost("addToCart")]
        public async Task<IActionResult> AddToCart(int count, int productId, CancellationToken cancellationToken)
        {
            var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (userId is null) return NotFound();
            var user = await _userManager.FindByIdAsync(userId);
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
        [HttpPut("increment/{productId}")]
         public async Task<IActionResult> IncreamentProduct(int productId, CancellationToken cancellationToken)
        {
            var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (userId is null) return NotFound();
            var user = await _userManager.FindByIdAsync(userId); if (user is null)
                return NotFound();
            var updatedCart = await _cartService.IncreamentProduct(user.Id, productId, cancellationToken);
            if (updatedCart == null) return NotFound();

            return Ok(new {
                msg = "Product quantity incremented successfully",
                cartItem = updatedCart
            });
        }
        [HttpPut("decrement/{productId}")]
         public async Task<IActionResult> DecreamentProduct(int productId, CancellationToken cancellationToken)
        {
            var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (userId is null) return NotFound();
            var user = await _userManager.FindByIdAsync(userId); if (user is null)
                return NotFound();
            var updatedCart = await _cartService.DecreamentProduct(user.Id, productId, cancellationToken);
            if (updatedCart == null) return NotFound();
            return Ok(new {
                msg = "Product quantity decremented successfully",
                cartItem = updatedCart
            });
        }

        [HttpDelete("remove/{productId}")]
        public async Task<IActionResult> DeleteProduct(int productId, CancellationToken cancellationToken)
        {
            var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (userId is null) return NotFound();
            var user = await _userManager.FindByIdAsync(userId); if (user is null)
                return Unauthorized(new { msg = "User not found" });

            var isDeleted = await _cartService.DeleteCartItemAsync(user.Id, productId, cancellationToken);

            if (!isDeleted)
                return NotFound(new { msg = "Product not found in cart" });

            return Ok(new { msg = "Product removed from cart successfully" });
        }
        [HttpPost("pay")]
        public async Task<IActionResult> Pay(CancellationToken cancellationToken)
        {
            var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (userId is null) return NotFound();
            var user = await _userManager.FindByIdAsync(userId); if (user is null)
                return Unauthorized(new { msg = "User not found" });

            var checkoutUrl = await _cartService.CreateStripeCheckoutSessionAsync(
                user.Id,
                Request.Scheme,
                Request.Host.Value,
                cancellationToken
            );

            if (checkoutUrl == null)
                return BadRequest(new { msg = "Cart is empty or payment session could not be created." });

            // لو شغال API بتبعت الـ URL للفرونت إند عشان يحول المستخدم لصفحة Stripe
            return Ok(new
            {
                msg = "Stripe session created successfully",
                url = checkoutUrl
            });
        }
    } 
}
