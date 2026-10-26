using System.Threading.Tasks;

namespace Ecommerce519.API.Repositories
{
    public class ProductRepository : Repository<product>, IProductRepository
    {
        private ApplicationDbContext _context;// = new();

        public ProductRepository(ApplicationDbContext context) : base(context)
        {
            _context = context;
        }

        public async Task AddRangeAsync(IEnumerable<product> products, CancellationToken cancellationToken = default)
        {
            await _context.AddRangeAsync(products, cancellationToken);
        }
    }
}
