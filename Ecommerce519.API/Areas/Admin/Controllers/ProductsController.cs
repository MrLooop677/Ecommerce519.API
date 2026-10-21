using Ecommerce519.API.Dtos.Response;
using Ecommerce519.API.ViewModel;
using Mapster;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore.Infrastructure;

namespace Ecommerce519.API.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Route("api/[Area]/[controller]")]
    [ApiController]
    public class ProductsController : ControllerBase
    {
        private readonly ApplicationDbContext _context;
        private readonly IProductRepository _productRepository;
        private readonly IRepository<Category> _categoryRepository;
        private readonly IRepository<Brand> _brandRepository;
        private readonly IRepository<ProductSubImg> _productSubImgRepository;
        private readonly IProductColorRepository _productColorRepository;
        private readonly ILogger<ProductsController> _logger;

        public ProductsController(
            ApplicationDbContext context,
            IProductRepository productRepository,
            IRepository<Category> categoryRepository,
            IRepository<Brand> brandRepository,
            IRepository<ProductSubImg> productSubImgRepository,
            IProductColorRepository productColorRepository,
            ILogger<ProductsController> logger
            )
            
        {
            _context = context;
            _productRepository = productRepository;
            _categoryRepository = categoryRepository;
            _brandRepository = brandRepository;
            _productSubImgRepository = productSubImgRepository;
            _productColorRepository = productColorRepository;
            _logger = logger;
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

        [HttpPost("CreateProduct")]
        [Authorize(Roles = $"{SD.SUPER_ADMIN_ROLE},{SD.ADMIN_ROLE},{SD.EMPLOYEE_ROLE}")]

        public async Task<IActionResult> CreateProduct(CreateProductRequest createProductRequest, CancellationToken cancellationToken)
        {
            var product = createProductRequest.Adapt<Product>();
            var transaction = _context.Database.BeginTransaction();
            try
            {
                if (createProductRequest.image is not null && createProductRequest.image.Length > 0)
                {
                    //create and set img
                    var fileName = Guid.NewGuid().ToString() + Path.GetExtension(createProductRequest.image.FileName);
                    var filePath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot\\images", fileName);
                    using (var stream = System.IO.File.Create(filePath))
                    {
                        await createProductRequest.image.CopyToAsync(stream, cancellationToken);
                    }
                    product.MainImg = fileName;
                }
                //var productCreated = _context.Products.Add(product);
                //_context.SaveChanges();
                var productCreated = await _productRepository.AddAsync(product, cancellationToken);
                await _productRepository.CommitAsync(cancellationToken);
                if (createProductRequest.subImages is not null && createProductRequest.subImages.Count > 0)
                {

                    foreach (var img in createProductRequest.subImages)
                    {
                        var fileName = Guid.NewGuid().ToString() + Path.GetExtension(img.FileName);
                        var filePath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot\\images", fileName);
                        using (var stream = System.IO.File.Create(filePath))
                        {
                            await img.CopyToAsync(stream, cancellationToken);
                        }
                        await _productSubImgRepository.AddAsync(new ProductSubImg
                        {
                            Img = fileName,
                            ProductId = productCreated.Id
                        }, cancellationToken);
                    }
                    await _productSubImgRepository.CommitAsync(cancellationToken);
                }
                if (createProductRequest.colors is not null  &&createProductRequest.colors.Any())
                {
                    foreach (var color in createProductRequest.colors)
                    {

                        await _productColorRepository.AddAsync(new ProductColor
                        {
                            Color = color,
                            ProductId = productCreated.Id,
                        }, cancellationToken);
                    }
                    await _productColorRepository.CommitAsync(cancellationToken);

                }
                //Response.Cookies.Append("success-notification", "Product created successfully!");
                transaction.Commit();
                return CreatedAtAction(nameof(GetProduct), new { id = productCreated.Id }, productCreated);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error occurred while creating product.");
                transaction.Rollback();
                return BadRequest(new ErrorModelResponse
                {
                    Code = "An error occurred while creating the product.",
                    Description = ex.Message,

                });

            }

        }

        [HttpGet("{id}")]
        [Authorize(Roles = $"{SD.SUPER_ADMIN_ROLE}, {SD.ADMIN_ROLE}")]
        public async Task<IActionResult> GetProduct(int id, CancellationToken cancellationToken)
        {
            //var selectedproduct = _context.Products.Include(p => p.ProductSubImages).Include(p => p.ProductColors).FirstOrDefault(c => c.ID == id);
            var selectedproduct = await _productRepository.GetOneAsync(includes: [p => p.productSubImages, p => p.ProductColors], expression: p => p.Id == id, cancellationToken: cancellationToken);
            if (selectedproduct == null)
            {
                return NotFound(new
                {
                    msg= "Product not found"
                });
            }


            return Ok(new 
            {
               selectedproduct
               
            });
        }

      
        [HttpDelete("delete-sub-image/{productId}/{img}")]
        [Authorize(Roles = $"{SD.SUPER_ADMIN_ROLE}, {SD.ADMIN_ROLE}")]
        public async Task<IActionResult> DeleteSubImg(int productId, string img, CancellationToken cancellationToken)
        {
            var productSubImg = await _productSubImgRepository.GetOneAsync(expression: e => e.Img == img && e.ProductId == productId, cancellationToken: cancellationToken);
            if (productSubImg != null)
            {
                _productSubImgRepository.Delete(productSubImg);
                //Remove old subimages from wwwroot\\product_images
                var oldPath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot\\images", productSubImg.Img);
                if (System.IO.File.Exists(oldPath))
                    System.IO.File.Delete(oldPath);

            }
            else
                return NotFound();

            await _productSubImgRepository.CommitAsync(cancellationToken);
            return NoContent();
        }
        [HttpDelete("Delete/{productId}")]
        [Authorize(Roles = $"{SD.SUPER_ADMIN_ROLE}, {SD.ADMIN_ROLE}")]
        public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
        {
            var deletedItem = await _productRepository.GetOneAsync(expression: c => c.Id == id, cancellationToken: cancellationToken);
            if (deletedItem == null)
            {
                return NotFound();
            }

            var oldPath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot\\images", deletedItem.MainImg);
            if (System.IO.File.Exists(oldPath))
                System.IO.File.Delete(oldPath);
            foreach (var subimg in deletedItem.productSubImages)
            {


                var subimgoldPath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot\\images", subimg.Img);
                if (System.IO.File.Exists(subimgoldPath))
                    System.IO.File.Delete(subimgoldPath);
            }

            
            //_context.Products.Remove(deletedItem);
            _productRepository.Delete(deletedItem);

            //_context.SaveChanges();
            await _productRepository.CommitAsync(cancellationToken);
            return NoContent();
        }

        [HttpPut("{id}")]
        [Authorize(Roles = $"{SD.SUPER_ADMIN_ROLE}, {SD.ADMIN_ROLE}")]
        public async Task<IActionResult> Edit(int id,UpdateProductRequest request, CancellationToken cancellationToken)
        {
            //var selectedproduct = _context.Products.Include(p => p.ProductSubImages).Include(p => p.ProductColors).FirstOrDefault(c => c.ID == product.ID);
            var selectedproduct = await _productRepository.GetOneAsync(includes: [p => p.productSubImages, p => p.ProductColors], expression: p => p.Id == id, cancellationToken: cancellationToken);
            if (selectedproduct is null)
                return RedirectToAction("NotFoundPage", "Home");

            if (request.image is not null)
            {
                if (request.image is not null && request.image.Length > 0)
                {
                    //create and set img
                    var fileName = Guid.NewGuid().ToString() + Path.GetExtension(request.image.FileName);
                    var filePath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot\\images", fileName);
                    using (var stream = System.IO.File.Create(filePath))
                    {
                     await request.image.CopyToAsync(stream);
                    }

                    //Remove old img from wwwroot
                    var oldPath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot\\images", selectedproduct.MainImg);
                    if (System.IO.File.Exists(oldPath))
                        System.IO.File.Delete(oldPath);

                    //Save New Img
                    selectedproduct.MainImg = fileName;
                }
            }
            // best bractes for update product
            //_context.Products.Update(product);
            selectedproduct.Name = request.Name;
            selectedproduct.Description = request.Description;
            selectedproduct.Price = request.Price;
            selectedproduct.Quantity = request.Quantity;
            selectedproduct.BrandId = request.BrandId;
            selectedproduct.CategoryId = request.CategoryId;
            selectedproduct.Discount = request.Discount;
            selectedproduct.Status = request.Status;
            _productRepository.Update(selectedproduct);
            await _productRepository.CommitAsync(cancellationToken);
            if (request.subImages is not null && request.subImages.Count > 0)
            {
                var oldProductSubImages = await _productSubImgRepository.GetAsync(e => e.ProductId == id);

                foreach (var item in oldProductSubImages)
                {
                    // Remove old Img in wwwroot
                    var oldPath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot\\images", item.Img);
                    if (System.IO.File.Exists(oldPath))
                        System.IO.File.Delete(oldPath);

                    _productSubImgRepository.Delete(item);
                }

                foreach (var img in request.subImages)
                {
                    var fileName = Guid.NewGuid().ToString() + Path.GetExtension(img.FileName);
                    var filePath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot\\images", fileName);
                    using (var stream = System.IO.File.Create(filePath))
                    {
                        img.CopyTo(stream);
                    }
                    await _productSubImgRepository.AddAsync(new ProductSubImg
                    {
                        Img = fileName,
                        ProductId = selectedproduct.Id
                    }, cancellationToken);
                    await _productSubImgRepository.CommitAsync(cancellationToken);
                }
            }

            if (request.colors is not null && request.colors.Any())
            {
                var ProductColors = await _productColorRepository.GetAsync(cancellationToken: cancellationToken, tracked: false);
                _productColorRepository.RemoveRange(ProductColors);

                foreach (var color in request.colors)
                {

                    await _productColorRepository.AddAsync(new ProductColor
                    {
                        Color = color,
                        ProductId = selectedproduct.Id,
                    }, cancellationToken);
                }
                await _productColorRepository.CommitAsync(cancellationToken);
            }

            await _productRepository.CommitAsync(cancellationToken);
            return NoContent();
        }

    }
}
