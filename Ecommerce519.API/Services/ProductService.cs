using Ecommerce519.API.Dtos.Response;
using Ecommerce519.API.ViewModel;
using Mapster;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;

namespace Ecommerce519.API.Services
{
    public class ProductService : IProductService
    {
        private readonly IProductRepository _productRepository;
        private readonly IRepository<Category> _categoryRepository;
        private readonly IRepository<Brand> _brandRepository;

        public ProductService(
            IProductRepository productRepository,
            IRepository<Category> categoryRepository,
            IRepository<Brand> brandRepository)
        {
            _productRepository = productRepository;
            _categoryRepository = categoryRepository;
            _brandRepository = brandRepository;
        }

        public async Task<(double totalPages, int currentPage, IEnumerable<ProductResponse> products)> GetFilteredProductsAsync(FilterProductRequest filterRequest, CancellationToken cancellationToken)
        {
            // 1. جلب المنتجات مع الـ Includes
            var products = await _productRepository.GetAsync(
                includes: [p => p.Category, p => p.Brand],
                tracked: false,
                cancellationToken: cancellationToken
            );

            // 2. تطبيق الفلاتر
            if (!string.IsNullOrWhiteSpace(filterRequest.name))
            {
                products = products.Where(p => p.Name.Contains(filterRequest.name.Trim()));
            }
            if (filterRequest.minPrice != null)
            {
                products = products.Where(p => p.Price - (p.Price * p.Discount / 100) > filterRequest.minPrice);
            }
            if (filterRequest.maxPrice != null)
            {
                products = products.Where(p => p.Price - (p.Price * p.Discount / 100) < filterRequest.maxPrice);
            }
            if (filterRequest.categoryId != null)
            {
                products = products.Where(p => p.CategoryId == filterRequest.categoryId);
            }
            if (filterRequest.brandId != null)
            {
                products = products.Where(p => p.BrandId == filterRequest.brandId);
            }

            // (لو حابب تستخدم الـ categories أو brands لاحقاً جوه اللوجيك سبهم، لو ملهمش لزمة ممكن تشيلهم)
            var categories = await _categoryRepository.GetAsync(tracked: false, cancellationToken: cancellationToken);
            var brands = await _brandRepository.GetAsync(tracked: false, cancellationToken: cancellationToken);

            // 3. حساب الـ Pagination
            var totalCount = products.Count();
            var pageSize = filterRequest.pageSize > 0 ? filterRequest.pageSize : 5; // قيمة افتراضية لو مش مبعوثة
            var page = filterRequest.page > 0 ? filterRequest.page : 1;

            var totalPages = (int)Math.Ceiling((double)totalCount / pageSize);

            var paginatedProducts = products
         .Skip((page - 1) * (int)filterRequest.pageSize)
         .Take((int)filterRequest.pageSize);
            // 4. المابينج باستخدام Mapster
            var productResponses = paginatedProducts.Adapt<ProductResponse[]>();

            return (totalPages, page, productResponses);
        }

        public async Task<ProductDetailsResponse?> GetProduct(int id, CancellationToken cancellationToken)
        {
            var selectedproduct = await _productRepository.GetOneAsync(
                includes: [p => p.Category, p => p.Brand, p => p.productSubImages, p => p.ProductColors],
                expression: p => p.Id == id,
                cancellationToken: cancellationToken
            );

            if (selectedproduct is null)
            {
                return null;
            }

            var relatedProductsQuery = await _productRepository.GetAsync(
         e => e.CategoryId==selectedproduct.CategoryId&& e.Id != selectedproduct.Id,
         includes: [e => e.Category],
         cancellationToken: cancellationToken
     );

            var limitedRelated = relatedProductsQuery.Skip(0).Take(4).ToList();

            return new ProductDetailsResponse
            {
                Product = selectedproduct.Adapt<ProductResponse>(),
                RelatedProducts = limitedRelated.Adapt<ProductResponse[]>()
            };
        }
    }
}
