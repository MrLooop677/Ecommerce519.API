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
    public class BrandsController : ControllerBase
    {
        private readonly IRepository<Brand> _brandRepository;

        public BrandsController(IRepository<Brand> brandRepository)
        {
            _brandRepository = brandRepository;
        }
        [HttpGet("GetAll")]
        [Authorize(Roles = $"{SD.SUPER_ADMIN_ROLE}, {SD.ADMIN_ROLE}, {SD.EMPLOYEE_ROLE}")]

        public async Task<IActionResult> GetAll(CancellationToken cancellationToken)
        {
            //var Brands = _context.Brands.AsQueryable().AsNoTracking();
            var Brands = await _brandRepository.GetAsync(tracked: false, cancellationToken: cancellationToken);
            return Ok(Brands.Select(e => new
            {
                e.Id,
                e.Name,
                e.Description,
                e.Status,
                e.Img

            }).AsEnumerable());
        }

        [HttpPost]
        public async Task<IActionResult> Create(CreateBrandRequest brandRequest, CancellationToken cancellationToken)
        {

            //using mapster to mapping between createBrandVM and brand
            Brand brand = brandRequest.Adapt<Brand>();
            if (brandRequest.Img is not null && brandRequest.Img.Length > 0)
            {
                //create and set img
                var fileName = Guid.NewGuid().ToString() + Path.GetExtension(brandRequest.Img.FileName);
                var filePath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot\\images", fileName);
                using (var stream = System.IO.File.Create(filePath))
                {
                    await brandRequest.Img.CopyToAsync(stream);
                }
                brand.Img = fileName;
            }
            //_context.Brands.Add(brand);
            //_context.SaveChanges();
            await _brandRepository.AddAsync(brand, cancellationToken);
            await _brandRepository.CommitAsync(cancellationToken);
            //Response.Cookies.Append("success-notification", "Brand created successfully!");
          return CreatedAtAction(nameof(GetOne), new { id = brand.Id }, brand);
        }

        [HttpGet("{id}")]
        [Authorize(Roles = $"{SD.SUPER_ADMIN_ROLE},{SD.ADMIN_ROLE}")]
        public async Task<IActionResult> GetOne(int id, CancellationToken cancellationToken)
        {
            //var selectedbrand = _context.Brands.FirstOrDefault(c => c.ID == id);
            var selectedbrand = await _brandRepository.GetOneAsync(c => c.Id == id, cancellationToken: cancellationToken);

            if (selectedbrand == null)
            {
                return RedirectToAction("NotFoundPage", "Home");
            }

            //return View(new UpdateBrandVM
            //{
            //    Id = selectedbrand.ID,
            //    Name = selectedbrand.Name,
            //    Description = selectedbrand.Description,
            //    Status = selectedbrand.Status,
            //    Img = selectedbrand.Img,
            //});
            //using mapster to mapping between selectedbrand and updateBrandVM
            var updatedBrandVM = selectedbrand.Adapt<UpdateBrandRequest>();
            return Ok(updatedBrandVM);

        }

    }
}
