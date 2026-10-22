using Ecommerce519.API.Dtos.Request;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Localization;

namespace Ecommerce519.API.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Route("api/[Area]/[controller]")]
    [ApiController]  
    //[Authorize]
    public class CategoriesController : ControllerBase
    {
        private readonly IRepository<Category> _categoryRepository;
        private readonly IStringLocalizer<LocalizationController> _localizer;
        public CategoriesController(IRepository<Category> categoryRepository,IStringLocalizer<LocalizationController> localizer)
        {
            _categoryRepository = categoryRepository;
            _localizer = localizer;
        }


        [HttpGet("GetAllCategories")]
        [Authorize(Roles = $"{SD.SUPER_ADMIN_ROLE},{SD.ADMIN_ROLE}")]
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
                msg= _localizer["AddCategory"].Value,
                category = category
            });
        }

        [HttpGet("GetCategory/{id}")]
        [Authorize(Roles = $"{SD.SUPER_ADMIN_ROLE},{SD.ADMIN_ROLE}")]
        public async Task<IActionResult> GetCategory(int id, CancellationToken cancellationToken)
        {
            var selectedCategory = await _categoryRepository.GetOneAsync(c => c.Id == id, cancellationToken: cancellationToken);
            if (selectedCategory == null)
            {
                return NotFound();
            }

            return Ok(new { msg = "Category found", category = selectedCategory });
        }

        [HttpPut("Edit/{id}")]
        [Authorize(Roles = $"{SD.SUPER_ADMIN_ROLE},{SD.ADMIN_ROLE}")]
        public async Task<IActionResult> Edit(int id, Category category, CancellationToken cancellationToken)
        {
            var categoryInDB = await _categoryRepository.GetOneAsync(e=>e.Id == id,cancellationToken: cancellationToken);

            if (categoryInDB == null)
            {
                return NotFound();
            }

            categoryInDB.Name = category.Name;
            categoryInDB.Description = category.Description;
            categoryInDB.Status = category.Status;

            await _categoryRepository.CommitAsync(cancellationToken);
            return NoContent();
        }
        [HttpDelete("Delete/{id}")]
        [Authorize(Roles = $"{SD.SUPER_ADMIN_ROLE},{SD.ADMIN_ROLE}")]
        public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
        {
            var deletedItem = await _categoryRepository.GetOneAsync(c => c.Id == id, cancellationToken: cancellationToken);
            if (deletedItem == null)
            {
                return NotFound(new { msg = "Category not found" });
            }


            _categoryRepository.Delete(deletedItem);
            await _categoryRepository.CommitAsync(cancellationToken);
            return NoContent();
        }
    }
}
