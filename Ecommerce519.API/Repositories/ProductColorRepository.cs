using System.Threading.Tasks;

namespace Ecommerce519.API.Repositories
{
    public class ProductColorRepository : Repository<ProductColor>, IProductColorRepository
    {
        private ApplicationDbContext _context;// = new();

        public ProductColorRepository(ApplicationDbContext context) : base(context) 
        {
            _context = context;
        }

        public void RemoveRange(IEnumerable<ProductColor> productColors)
        {
            _context.RemoveRange(productColors);
        }
    }
}
