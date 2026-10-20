using Ecommerce519.API.Dtos.Response;
using Ecommerce519.API.ViewModel;
using Mapster;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace Ecommerce519.API.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Route("api/[Area]/[controller]")]
    [ApiController]
    public class ProductsController : ControllerBase
    {
        private readonly IProductRepository _productRepository;
        private readonly IRepository<Category> _categoryRepository;
        private readonly IRepository<Brand> _brandRepository;
        public ProductsController(IProductRepository productRepository,IRepository<Category> categoryRepository,IRepository<Brand> brandRepository)
        {
            _productRepository = productRepository;
            _categoryRepository = categoryRepository;
            _brandRepository = brandRepository;
        }
        [HttpPost("getAllProducts")]
        [Authorize(Roles = $"{SD.SUPER_ADMIN_ROLE},{SD.ADMIN_ROLE},{SD.EMPLOYEE_ROLE}")]
        public async Task<IActionResult> getAllProducts( FilterProductRequest FilterProductRequest, CancellationToken cancellationToken)
        {
            var Products = await _productRepository.GetAsync(includes: [p => p.Category, p => p.Brand], tracked: false, cancellationToken: cancellationToken);
            if (FilterProductRequest.name != null)
            {
                Products = Products.Where(p => p.Name.Contains(FilterProductRequest.name.Trim()));
            }
            if (FilterProductRequest.minPrice != null)
            {
                Products = Products.Where(p => p.Price - (p.Price * p.Discount / 100) > FilterProductRequest.minPrice);
            }
            if (FilterProductRequest.maxPrice != null)
            {
                Products = Products.Where(p => p.Price - (p.Price * p.Discount / 100) < FilterProductRequest.maxPrice);
            }
            if (FilterProductRequest.categoryId != null)
            {
                Products = Products.Where(p => p.CategoryId == FilterProductRequest.categoryId);
            }
            if (FilterProductRequest.brandId != null)
            {
                Products = Products.Where(p => p.BrandId == FilterProductRequest.brandId);
            }

            if (FilterProductRequest.lessQuantity)
            {
                Products = Products.OrderBy(p => p.Quantity);
            }

            
            var categories = await _categoryRepository.GetAsync(tracked: false, cancellationToken: cancellationToken);
            var brands = await _brandRepository.GetAsync(tracked: false, cancellationToken: cancellationToken);


            //pagination 
            PaginationResponse paginationResponse = new();

            var totalCount = Products.Count();
            var totalPage = Math.Ceiling(totalCount / FilterProductRequest.pageSize);
            paginationResponse.TotalPages = totalPage;
            paginationResponse.CurrentPage = FilterProductRequest.page;
            Products = Products.Skip((FilterProductRequest.page - 1) * (int)FilterProductRequest.pageSize).Take((int)FilterProductRequest.pageSize);
            var productResponses = Products.Adapt<ProductResponse[]>();
            return Ok(  new {
            
                totalPage= paginationResponse.TotalPages,
                currentPage= paginationResponse.CurrentPage,
                products= productResponses
            });
        }
    }
}
