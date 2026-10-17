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


        [HttpGet("GetCategories")]
        public async Task<IActionResult> GetCategories(CancellationToken cancellationToken)
        {
            var Categories = await _categoryRepository.GetAsync(tracked: false, cancellationToken: cancellationToken);
            return Ok(Categories.AsEnumerable());
        }

        [HttpPost("Create")]
        public async Task<IActionResult> Create(Category category, CancellationToken cancellationToken)
        {

            await _categoryRepository.AddAsync(category, cancellationToken);
            await _categoryRepository.CommitAsync(cancellationToken);
            return Ok(new {
                msg= "Category created successfully",
            });
        }
    }
}
