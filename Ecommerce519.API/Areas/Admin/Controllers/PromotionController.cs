using Mapster;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace Ecommerce519.API.Areas.Admin.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class PromotionController : ControllerBase
    {
        private readonly IRepository<Product> _productRepository;
        private readonly IRepository<Promotion> _promotionRepository;

        public PromotionController( IRepository<Product> productRepository,IRepository<Promotion> promotionRepository )
        {
            _productRepository = productRepository;
            _promotionRepository = promotionRepository;
        }
        [HttpGet("GetAllPromotions")]
        public async Task<IActionResult> GetAllPromotions(CancellationToken cancellationToken)
        {
            var Promotions = await _promotionRepository.GetAsync(tracked: false, cancellationToken: cancellationToken);
            return Ok(Promotions);
        }

        [HttpPost("createPromotion")]
        public async Task<IActionResult> Create(PromotionRequest promotionRequest, CancellationToken cancellationToken)
        {

           var promotion = promotionRequest.Adapt<Promotion>();

            await _promotionRepository.AddAsync(promotion, cancellationToken);
            await _promotionRepository.CommitAsync(cancellationToken);
            //Response.Cookies.Append("success-notification", "Promotion created successfully!");
            return CreatedAtAction(nameof(GetOne), new { id = promotion.Id }, promotion);
        }

        [HttpGet("{id}")]
        [Authorize(Roles = $"{SD.SUPER_ADMIN_ROLE},{SD.ADMIN_ROLE}")]

        public async Task<IActionResult> GetOne(int id, CancellationToken cancellationToken)
        {
            //var selectedbrand = _context.Brands.FirstOrDefault(c => c.ID == id);
            var selectedpromotion = await _promotionRepository.GetOneAsync(c => c.Id == id, cancellationToken: cancellationToken);

            if (selectedpromotion == null)
            {
                return NotFound();
            }


            return Ok(selectedpromotion);

        }
        [HttpPut("edit/{id}")]
        [Authorize(Roles = $"{SD.SUPER_ADMIN_ROLE},{SD.ADMIN_ROLE}")]
        public async Task<IActionResult> Edit(int id, UpdatePromotionRequest updatePromotionRequest, CancellationToken cancellationToken)
        {
           
            var selectedpromotion = await _promotionRepository.GetOneAsync(c => c.Id == id, tracked: false, cancellationToken: cancellationToken);
            if (selectedpromotion is null)
                return NotFound();

            _promotionRepository.Update(selectedpromotion);
            await _promotionRepository.CommitAsync(cancellationToken);

            return NoContent();
        }
        [Authorize(Roles = $"{SD.SUPER_ADMIN_ROLE},{SD.ADMIN_ROLE}")]
        [HttpDelete("{id}")]
        public async Task<IActionResult> Delete(int id)
        {
            //var deletedItem = _context.Brands.FirstOrDefault(c => c.ID == id);
            var deletedItem = await _promotionRepository.GetOneAsync(c => c.Id == id);
            if (deletedItem == null)
            {
                return RedirectToAction("NotFoundPage", "Home");
            }


            //_context.Brands.Remove(deletedItem);
            _promotionRepository.Delete(deletedItem);

            //_context.SaveChanges();
            await _promotionRepository.CommitAsync();

            return NoContent();
        }
    }
}
