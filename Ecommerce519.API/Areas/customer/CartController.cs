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

        [HttpGet("/getCarts")]
        public async Task<IActionResult> getCart(string code,
     CancellationToken cancellationToken)
        {
            var user = await _userManager.GetUserAsync(User);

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
        


     public async Task<IActionResult> IncreamentProduct(int productId, CancellationToken cancellationToken)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user is null)
                return NotFound();
            var updatedCart = await _cartService.IncreamentProduct(user.Id, productId, cancellationToken);
            if (updatedCart == null) return NotFound();

            return Ok(new {
                msg = "Product quantity incremented successfully",
                cartItem = updatedCart
            });
        }

         public async Task<IActionResult> DecreamentProduct(int productId, CancellationToken cancellationToken)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user is null)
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
            var user = await _userManager.GetUserAsync(User);
            if (user is null)
                return Unauthorized(new { msg = "User not found" });

            var isDeleted = await _cartService.DeleteCartItemAsync(user.Id, productId, cancellationToken);

            if (!isDeleted)
                return NotFound(new { msg = "Product not found in cart" });

            return Ok(new { msg = "Product removed from cart successfully" });
        }
    } 
}
