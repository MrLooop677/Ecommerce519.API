using Ecommerce519.API.Dtos.Response;
using Ecommerce519.API.ViewModel;
using Mapster;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Ecommerce519.API.Areas.customer
{
    [Area("customer")]
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    public class ValuesController : ControllerBase
    {
        private readonly ApplicationDbContext _context;
        private readonly IProductRepository _productRepository;
        private readonly IRepository<Category> _categoryRepository;
        private readonly IRepository<Brand> _brandRepository;
        private readonly IProductService _productService;

        public ValuesController(ApplicationDbContext context, IProductRepository productRepository, IRepository<Category> categoryRepository, IRepository<Brand> brandRepository, IProductService productService)
        {
            _context = context;
            _productRepository = productRepository;
            _categoryRepository = categoryRepository;
            _brandRepository = brandRepository;
            _productService = productService;
        }
        [HttpPost("getAllProducts")]
        public async Task<IActionResult> getAllProducts(FilterProductRequest FilterProductRequest, CancellationToken cancellationToken)
        {
            var (totalPages, currentPage, products) = await _productService.GetFilteredProductsAsync(FilterProductRequest, cancellationToken);
            return Ok(new
            {

                totalPage = totalPages,
                currentPage = currentPage,
                products = products
            });
        }


        [HttpGet("{id}")]
        public async Task<IActionResult> GetProduct(int id, CancellationToken cancellationToken)
        {
            var selectedproduct = await _productService.GetProduct(id, cancellationToken);
            if (selectedproduct == null)
            {
                return NotFound(new
                {
                    msg = "Product not found"
                });
            }

            return Ok(new
            {
               Product= selectedproduct.Product,
                RelatedProducts = selectedproduct.RelatedProducts

            });
        }
    }
}
