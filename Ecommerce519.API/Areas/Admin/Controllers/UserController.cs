using Ecommerce519.API.Reports;
using Mapster;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using QuestPDF.Fluent;

namespace Ecommerce519.API.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Route("api/[area]/[controller]")]
    [ApiController]
    public class UserController : ControllerBase
    {
        private UserManager<ApplicationUser> _userManager;

        public UserController(UserManager<ApplicationUser> userManager)
        {
            _userManager = userManager;
        }

        [HttpGet]
        public IActionResult GetAll()
        {

            return Ok(_userManager.Users.Adapt<IEnumerable<UserResponse>>());
        }

        [HttpPut("LockUnLock/{id}")]
        public async Task<IActionResult> LockUnLock(string id)
        {
            var user = await _userManager.FindByIdAsync(id);

            if (user == null)
                return NotFound();

            if (_userManager.IsInRoleAsync(user, SD.SUPER_ADMIN_ROLE).GetAwaiter().GetResult())
            {
                return BadRequest(new ErrorModelResponse
                {
                    Code = "You can not lock/unlock for this user",
                    Description = $"You can not lock/unlock {user.FirstName} {user.LastName}"
                });
            }
            user.LockoutEnabled = !user.LockoutEnabled;
            if (user.LockoutEnabled)
                user.LockoutEnd = DateTime.Now.AddDays(30);
            else
                user.LockoutEnd = null;
            await _userManager.UpdateAsync(user);

            return Ok(new
            {
                message = $"Update Status {user.FirstName} {user.LastName}"
            });

        }

        [HttpGet("users-pdf")]
        public async Task<IActionResult> DownloadUsersReport()
        {
            // 1. جلب البيانات من الداتابيس
            var users = _userManager.Users.Select(u => new UserReportModel
            {
                Name = u.UserName ?? "N/A",
                Email = u.Email ?? "N/A",
                Role = "Customer" // أو جلب الـ Roles الفعلية
            }).ToList();

            // 2. إنشاء كائن الـ Report وتمرير البيانات إليه
            var document = new SampleReport(users);

            // 3. تحويله إلى مصفوفة Bytes
            byte[] pdfBytes = document.GeneratePdf();

            // 4. إرجاع الملف للنزول المباشر (Download)
            return File(pdfBytes, "application/pdf", "UsersReport.pdf");
        }
    }
}
