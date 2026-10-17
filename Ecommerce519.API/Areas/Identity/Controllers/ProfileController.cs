using Mapster;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace Ecommerce519.API.Areas.Identity.Controllers
{
    [Route("[Area]/[controller]")]
    [ApiController]
    [Authorize]
    [Area("Identity")]
    public class ProfileController : ControllerBase
    {
        private readonly UserManager<ApplicationUser> _userManager;

        public ProfileController(UserManager<ApplicationUser> userManager)
        {

            _userManager = userManager;
        }
        [HttpGet]
        public async Task<IActionResult> GetInfo()
        {
            var user = await _userManager.GetUserAsync(User);

            if (user == null)
                return NotFound();

           

            var userResponse = user.Adapt<ApplicationUserResponse>();
            return Ok(userResponse);
        }

        [HttpPut("UpdateProfile")]
        public async Task<IActionResult> UpdateProfile(ApplicationUserRequest applicationUserRequest)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user is null)
                return NotFound();

            var names = applicationUserRequest.FullName.Split(' ');
            user.FirstName = names[0];
            user.LastName = names[1];
            user.PhoneNumber = applicationUserRequest.PhoneNumber;
            user.Address = applicationUserRequest.Address;
            var result = await _userManager.UpdateAsync(user);
            if (!result.Succeeded)
            {
              return BadRequest(result.Errors);
            }
            return Ok(new { 
            
                msg= "Profile updated successfully"
            });
        }

        [HttpPut("UpdatePassword")]
        public async Task<IActionResult> UpdatePassword(ApplicationUserRequest applicationUserRequest)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user is null)
                return NotFound();

            if (applicationUserRequest.CurrentPassword is null || applicationUserRequest.NewPassword is null)
            {
               
                return BadRequest(new ErrorModelResponse { 
                Code = "matching Current passwords & new passwords",
                    Description = "Current password and new password are required.",

                });
            }
            var result = await _userManager.ChangePasswordAsync(user, applicationUserRequest.CurrentPassword, applicationUserRequest.NewPassword);
            if (!result.Succeeded)
            {
                return BadRequest(new ErrorModelResponse
                {
                    Code = "Password change failed",
                    Description = string.Join(", ", result.Errors.Select(e => e.Description)),
                    DateTime = DateTime.UtcNow
                });
            }


            return Ok(new { 
                msg = "Password updated successfully"
            });
        }
    }
}
