using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Stripe.Checkout;
using Microsoft.AspNetCore.Http;
using Mapster;
using Ecommerce519.API.Dtos.Response;


namespace Ecommerce519.API.Services
{
    public class CartService : ICartService
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly IRepository<Cart> _cartRepository;
        private readonly IRepository<Promotion> _promotionRepository;
        private readonly IRepository<product> _productRepository;
        private readonly IRepository<Order> _orderRepository;
        private readonly IOrderItemRepository _orderItemRepository;

        public CartService(UserManager<ApplicationUser> userManager, IRepository<Cart> cartRepository, IRepository<Promotion> promotionRepository, IRepository<product> productRepository, IRepository<Order> orderRepository, IOrderItemRepository   orderItemRepository)
        {
            _userManager = userManager;
            _cartRepository = cartRepository;
            _promotionRepository = promotionRepository;
            _productRepository = productRepository;
            _orderRepository = orderRepository;
            _orderItemRepository = orderItemRepository;
        }

        public async Task<(IEnumerable<Cart> Cart, ErrorModelResponse Error)> GetUserCartAsync(string userId, string code, CancellationToken cancellationToken)
        {

            ErrorModelResponse errorModelResponse = new ErrorModelResponse();
            var cart = await _cartRepository.GetAsync(
                e => e.ApplicationUserId == userId,
                includes: [e => e.Product], cancellationToken: cancellationToken);


            if (!string.IsNullOrWhiteSpace(code))
            {

                var promotion = await _promotionRepository.GetOneAsync(e => e.Code == code && e.IsValid);

                if (promotion is not null)
                {
                    var result = cart.FirstOrDefault(e => e.ProductId == promotion.ProductId);

                    if (result is not null)
                        result.Price -= result.Product.Price * (promotion.Discount / 100);

                    await _cartRepository.CommitAsync();
                }
                else
                {
                    errorModelResponse = new()
                    {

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


        public async Task<Cart?> IncreamentProduct(string userId, int productId, CancellationToken cancellationToken)
        {
            var cartItem = await _cartRepository.GetOneAsync(
                expression: e => e.ProductId == productId && e.ApplicationUserId == userId,
                includes: [e => e.Product], // لو حابب ترجع تفاصيل المنتج معاه
                cancellationToken: cancellationToken
            );

            if (cartItem == null) return null;

            cartItem.Count++;
            await _cartRepository.CommitAsync(cancellationToken);

            return cartItem;
        }

        public async Task<Cart?> DecreamentProduct(string userId, int productId, CancellationToken cancellationToken)
        {

            var cartItem = await _cartRepository.GetOneAsync(e => e.ProductId == productId && e.ApplicationUserId == userId);
            if (cartItem == null) return null;


            if (cartItem.Count <= 1)
                _cartRepository.Delete(cartItem);

            else
                cartItem.Count--;
            await _cartRepository.CommitAsync(cancellationToken);
            return cartItem;
        }

        public async Task<bool> DeleteCartItemAsync(string userId, int productId, CancellationToken cancellationToken)
        {
            var cartItem = await _cartRepository.GetOneAsync(
                expression: e => e.ProductId == productId && e.ApplicationUserId == userId,
                cancellationToken: cancellationToken
            );

            if (cartItem == null)
                return false;

            _cartRepository.Delete(cartItem);
            await _cartRepository.CommitAsync(cancellationToken);

            return true;
        }

        public async Task<string?> CreateStripeCheckoutSessionAsync(string userId, string scheme, string host, CancellationToken cancellationToken)
        {
            var cartItems = await _cartRepository.GetAsync(
                c => c.ApplicationUserId == userId,
                includes: [c => c.Product],
                cancellationToken: cancellationToken
            );

            if (!cartItems.Any())
                return null;

            var order = await _orderRepository.AddAsync(new()
            {
                TotalPrice = cartItems.Sum(c => c.Price * c.Count),
                ApplicationUserId = userId,
                Status = OrderStatus.Pending,
                SessionId = "TEMP_SESSION_ID"
            });
            await _orderRepository.CommitAsync(cancellationToken);

            var options = new SessionCreateOptions
            {
                AllowedPaymentMethodTypes = new List<string> { "card" },
                LineItems = new List<SessionLineItemOptions>(),
                Mode = "payment",
                SuccessUrl = $"{scheme}://{host}/api/customer/checkout/success?orderId={order.Id}",
                CancelUrl = $"{scheme}://{host}/api/customer/checkout/cancel?orderId={order.Id}",
            };

            foreach (var item in cartItems)
            {
                options.LineItems.Add(
                    new SessionLineItemOptions
                    {
                        PriceData = new SessionLineItemPriceDataOptions
                        {
                            Currency = "egp",
                            ProductData = new SessionLineItemPriceDataProductDataOptions
                            {
                                Name = item.Product.Name,
                                Description = item.Product.Description ?? "No description",
                            },
                            UnitAmount = (long)(item.Price * 100), // ضرب في 100 لإن Stripe بيتعامل بالقروش
                        },
                        Quantity = item.Count, // تأكد من حالة الحرف C (Count أو count)
                    }
                );
            }

            var service = new SessionService();
            // استخدام النسخة غير المتزامنة CreateAsync من Stripe لعدم عمل Block للـ Thread
            var session = await service.CreateAsync(options, cancellationToken: cancellationToken);

            order.SessionId = session.Id;

            await _orderRepository.CommitAsync(cancellationToken);
            return session.Url; // إرجاع رابط الدفع الخاص بـ Stripe
        }

    }
}
