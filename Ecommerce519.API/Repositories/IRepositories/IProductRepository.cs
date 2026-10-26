using Microsoft.EntityFrameworkCore;

namespace Ecommerce519.API.Repositories.IRepositories
{
    public interface IProductRepository : IRepository<product>
    {
        Task AddRangeAsync(IEnumerable<product> products, CancellationToken cancellationToken = default);
    }
}
