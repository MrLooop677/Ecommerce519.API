using Ecommerce519.API.Dtos.Request;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace Ecommerce519.API.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Route("api/[Area]/[controller]")]
    [ApiController]  
    //[Authorize]
    public class CategoriesController : ControllerBase
    {
        private readonly IRepository<Category> _categoryRepository;
        public CategoriesController(IRepository<Category> categoryRepository)
        {
            _categoryRepository = categoryRepository;
        }


        [HttpGet("GetAllCategories")]
        //[Authorize(Roles = $"{SD.SUPER_ADMIN_ROLE},{SD.ADMIN_ROLE}")]
        public async Task<IActionResult> GetAllCategories(CancellationToken cancellationToken)
        {
            var Categories = await _categoryRepository.GetAsync(tracked: false, cancellationToken: cancellationToken);
            return Ok(Categories.AsEnumerable());
        }

        [HttpPost("Create")]
        //[Authorize(Roles = $"{SD.SUPER_ADMIN_ROLE},{SD.ADMIN_ROLE}")]

        public async Task<IActionResult> Create(CreateCategoryRequest request, CancellationToken cancellationToken)
        {
            var category = new Category
            {
                Name = request.Name,
                Description = request.Description,
                Status = request.Status
            };
            await _categoryRepository.AddAsync(category, cancellationToken);
            await _categoryRepository.CommitAsync(cancellationToken);
            return StatusCode(StatusCodes.Status201Created, new {
                msg= "Category created successfully",
                category = category
            });
        }

        [HttpGet("GetCategory/{id}")]
        //[Authorize(Roles = $"{SD.SUPER_ADMIN_ROLE},{SD.ADMIN_ROLE}")]
        public async Task<IActionResult> GetCategory(int id, CancellationToken cancellationToken)
        {
            var selectedCategory = await _categoryRepository.GetOneAsync(c => c.Id == id, cancellationToken: cancellationToken);
            if (selectedCategory == null)
            {
                return NotFound("category not found");
            }

            return Ok(new { msg = "Category found", category = selectedCategory });
        }
    }
}
