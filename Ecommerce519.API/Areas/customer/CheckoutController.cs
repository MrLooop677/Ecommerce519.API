using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity.UI.Services;
using Microsoft.AspNetCore.Mvc;
using Stripe.Checkout;

namespace Ecommerce519.API.Areas.customer
{
    //[Authorize]
    [Area("customer")]
    [Route("api/[area]/[controller]")]
    [ApiController]
    public class CheckoutController : ControllerBase
    {
        private readonly IRepository<Order> _orderRepository;
        private readonly IEmailSender _emailSender;
        private readonly IOrderItemRepository _orderItemRepository;
        private readonly IRepository<Cart> _cartRepository;
        public CheckoutController(IRepository<Order> orderRepository, IEmailSender emailSender,IOrderItemRepository orderItemRepository,IRepository<Cart> cartRepository)
        {
            _orderRepository = orderRepository;
            _emailSender = emailSender;
            _orderItemRepository = orderItemRepository;
            _cartRepository = cartRepository;
        }
        [AllowAnonymous]
        [HttpGet("success")]
        public async Task<IActionResult> Success(int orderId)
        {  //send email
            var order=await _orderRepository.GetOneAsync(o => o.Id == orderId,includes: [o => o.ApplicationUser]);
            if (order is null) return NotFound();
            await _emailSender.SendEmailAsync(order.ApplicationUser.Email!, "Order Confirmed", $"<h1>Your order has been confirmed-{order.TotalPrice}</h1>");


            //update order
            order.Status = OrderStatus.InProcessing;

            var service=new SessionService();
            var transaction = service.Get(order.SessionId);
            order.TransactionId = transaction.PaymentIntentId;
            //transfer cart to order table
            var cart=await _cartRepository.GetAsync(c => c.ApplicationUserId == order.ApplicationUserId, includes: [c => c.Product]);
            if(cart is null) return NotFound();

            List<OrderItem> orderItems = cart.Select(c => new OrderItem
            {
                OrderId = order.Id,
                ProductId = c.ProductId,
                Count = c.Count,
                Price = c.Price
            }).ToList();

            await _orderItemRepository.AddRangeAsync(orderItems);
           await _orderItemRepository.CommitAsync();

            //decrease product quantity
            foreach (var item in cart)
            {
                item.Product.Quantity -= item.Count;
            }


            //delete cart
            foreach (var item in cart)
                _cartRepository.Delete(item);

            await _cartRepository.CommitAsync();

            return Ok(new { 
                msg= "Order confirmed and email sent successfully",
            });
        }
    }
}
