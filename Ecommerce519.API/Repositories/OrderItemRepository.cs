using System.Threading.Tasks;

namespace Ecommerce519.API.Repositories
{
    public class OrderItemRepository : Repository<OrderItem>, IOrderItemRepository
    {
        private ApplicationDbContext _context;// = new();

        public OrderItemRepository(ApplicationDbContext context) : base(context)
        {
            _context = context;
        }

        public async Task AddRangeAsync(IEnumerable<OrderItem> orderItems, CancellationToken cancellationToken = default)
        {
            await _context.AddRangeAsync(orderItems, cancellationToken);
        }
    }
}
