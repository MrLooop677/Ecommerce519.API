using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Stripe.Checkout;
using Microsoft.AspNetCore.Http;


namespace Ecommerce519.API.Services
{
    public class CartService: ICartService
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly IRepository<Cart> _cartRepository;
        private readonly IRepository<Promotion> _promotionRepository;
        private readonly IRepository<Product> _productRepository;

        public CartService(UserManager<ApplicationUser> userManager, IRepository<Cart> cartRepository, IRepository<Promotion> promotionRepository, IRepository<Product> productRepository)
        {
            _userManager = userManager;
            _cartRepository = cartRepository;
            _promotionRepository = promotionRepository;
            _productRepository = productRepository;
        }

        public async Task<(IEnumerable<Cart> Cart, ErrorModelResponse Error)> GetUserCartAsync(string userId,string code, CancellationToken cancellationToken)
        {

            ErrorModelResponse errorModelResponse=new ErrorModelResponse() ;
            var cart = await _cartRepository.GetAsync(
                e => e.ApplicationUserId == userId,
                includes: [e => e.Product],cancellationToken: cancellationToken);


            if (!string.IsNullOrWhiteSpace(code)) {

                var promotion = await _promotionRepository.GetOneAsync(e => e.Code == code && e.IsValid);

                if (promotion is not null)
                {
                    var result = cart.FirstOrDefault(e => e.ProductId == promotion.ProductId);

                    if (result is not null)
                        result.Price -= result.Product.Price * (promotion.Discount / 100);

                    await _cartRepository.CommitAsync();
                }
                else {
                    errorModelResponse = new() {

                        Code = "InvalidPromotionCode",
                        Description = "The promotion code is invalid or has expired.",
                    };
                }


            }
            return (cart, errorModelResponse);
        }
        public async Task<Cart?> AddToCartAsync(string userId, int count, int productId, CancellationToken cancellationToken)
        {
            // 1. ندور هل المنتج موجود أصلاً في عربة اليوزر دي ولا لأ؟
            var existingCartItem = await _cartRepository.GetOneAsync(
                expression: e => e.ApplicationUserId == userId && e.ProductId == productId,
                cancellationToken: cancellationToken
            );

            // 2. لو المنتج موجود بالفعل، نزود الكمية فقط
            if (existingCartItem != null)
            {
                existingCartItem.Count += count;
                await _cartRepository.CommitAsync(cancellationToken);
                return existingCartItem;
            }

            // 3. لو المنتج مش موجود في العربة، نجيبه من جدول المنتجات عشان نعرف سعره الأصلي
            var product = await _productRepository.GetOneAsync(
                expression: e => e.Id == productId,
                cancellationToken: cancellationToken
            );

            if (product == null)
            {
                return null; // المنتج الأساسي غير مش موجود في النظام
            }

            // 4. إنشاء عربة تسوق جديدة لهذا المنتج
            var newCartItem = new Cart
            {
                ProductId = productId,
                ApplicationUserId = userId,
                Count = count,
                Price = product.Price // حفظ السعر وقت الإضافة
            };

            await _cartRepository.AddAsync(newCartItem, cancellationToken);
            await _cartRepository.CommitAsync(cancellationToken);

            return newCartItem;
        }




    }
}
