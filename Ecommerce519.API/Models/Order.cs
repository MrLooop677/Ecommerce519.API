
namespace Ecommerce519.API.Models
{
   public enum TransactionType
    {
       Visa,
       Cash
    }
    public enum OrderStatus
    {
        Pending,
        InProcessing,
        Shipped,
        Canceled,
    }
    public class Order
    {
        public int Id { get; set; }
        public DateTime DateTime { get; set; } = DateTime.Now;
        public decimal TotalPrice { get; set; }
        public TransactionType TransactionType { get; set; } = TransactionType.Visa;
        public string SessionId { get; set; }
        public string? TransactionId { get; set; }
        public string? CarrierId { get; set; }
        public string? CarrierName { get; set; }
        public DateTime ShappedDate { get; set; }
        public OrderStatus Status { get; set; } = OrderStatus.Pending;
        public string ApplicationUserId { get; set; }
        public ApplicationUser ApplicationUser { get; set; }

    }
}
