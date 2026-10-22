using Ecommerce519.API.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.UI.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;

namespace Ecommerce519.API.Areas.Identity.Controllers
{
    [Route("[Area]/[controller]")]
    [ApiController]
    [Area("Identity")]
    public class AccountController : ControllerBase
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly IEmailSender _emailSender;
        private readonly SignInManager<ApplicationUser> _signInManager;
        private readonly IRepository<ApplicationUserOTP> _applicationUserOTPRepository;
        private readonly ITokenService _tokenService;

        public AccountController(UserManager<ApplicationUser> userManager, IEmailSender emailSender, SignInManager<ApplicationUser> signInManager, IRepository<ApplicationUserOTP> applicationUserOTPRepository, ITokenService tokenService)
        {
            _userManager = userManager;
            _emailSender = emailSender;
            _signInManager = signInManager;
            _applicationUserOTPRepository = applicationUserOTPRepository;
            _tokenService = tokenService;
        }
        [HttpPost("Register")]
        //[Route("Register")]
        public async Task<IActionResult> Register(RegisterRequest registerRequest)
        {
            //if (!ModelState.IsValid)
            //    return View(registerRequest);

            var user = new ApplicationUser()
            {
                FirstName = registerRequest.FirstName,
                LastName = registerRequest.LastName,
                Email = registerRequest.Email,
                UserName = registerRequest.UserName,
            };

            var result = await _userManager.CreateAsync(user, registerRequest.Password);

            if (!result.Succeeded)
            {
                //foreach (var item in result.Errors)
                //{
                //    ModelState.AddModelError(string.Empty, item.Code);
                //}

                //return View(registerRequest);
                return BadRequest(new
                {
                    msg = "Register Failed", 
                    errors = result.Errors.Select(e => e.Description)
                });
            }

            // Send Confirmation Mail
            var token = await _userManager.GenerateEmailConfirmationTokenAsync(user);
            var link = Url.Action(nameof(ConfirmEmail), "Account", new { area = "Identity", token, userId = user.Id }, Request.Scheme);

            await _emailSender.SendEmailAsync(registerRequest.Email, "Ecommerce 519 Api - Confirm Your Email!"
                , $"<h1>Confirm Your Email By Clicking <a href='{link}'>Here</a></h1>");

            await _userManager.AddToRoleAsync(user, SD.CUSTOMER_ROLE);

            return Ok(new
            {
                msg = "Register Success"
            });
        }
        [HttpGet("ConfirmEmail")]
        public async Task<IActionResult> ConfirmEmail(string userId, string token)
        {
            var user = await _userManager.FindByIdAsync(userId);

            if (user is null)
               return NotFound(new {
                   msg = "User Not Found", 
               });

            var result = await _userManager.ConfirmEmailAsync(user, token);

            if (!result.Succeeded)
                return BadRequest(new
                {
                    msg = "Confirm Email Failed",
                    errors = result.Errors.Select(e => e.Description)
                });
            else
                return Ok(new
                {
                    msg = "Confirm Email Success"
                });

        }

        [HttpPost("Login")]
        public async Task<IActionResult> Login(LoginRequest loginRequest)
        {
          

            var user = await _userManager.FindByNameAsync(loginRequest.UserNameOREmail) ?? await _userManager.FindByEmailAsync(loginRequest.UserNameOREmail);

            if (user is null)
            {
                return NotFound(new ErrorModelResponse
                {
                    Code = "Invalid Credentials",
                    Description = "Invalid User Name / Email OR Password"
                });
            }


            var result = await _signInManager.PasswordSignInAsync(user, loginRequest.Password, loginRequest.RememberMe, lockoutOnFailure: true);

            //Generate JWT Token Here and Return it to the Client
           
            var userRoles =  await  _userManager.GetRolesAsync(user);

            if (!result.Succeeded)
            {
                if (result.IsLockedOut)
                   return NotFound(new  ErrorModelResponse
                   {
                       Code= "Too many failed attempts",
                       Description = "Too many failed attempts, try again after 5 min"
                   });
                else if (!user.EmailConfirmed)
                    return NotFound(new ErrorModelResponse
                    {
                        Code = "Email Not Confirmed",
                        Description = "Please Confirm Your Email First!!"
                    });
                else
                    return NotFound(new ErrorModelResponse
                    {
                        Code = "Invalid Credentials",
                        Description = "Invalid User Name / Email OR Password"
                    });

            }
            var claims = new[]
{
                new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
                new Claim(ClaimTypes.Email, user.Email! ),
                new Claim(ClaimTypes.NameIdentifier, user.Id),
                new Claim(ClaimTypes.Name, user.UserName!),
                new Claim(ClaimTypes.Role, String.Join(",", userRoles)),
                new Claim("TokenVersion", user.TokenVersion.ToString())
            };

            var accessToken = _tokenService.GenerateAccessToken(claims);
            var refreshToken = _tokenService.GenerateRefreshToken();
            //set refresh token in user table
            user.RefreshToken = refreshToken;
            user.RefreshTokenExpiryTime = DateTime.UtcNow.AddDays(7);
            await _userManager.UpdateAsync(user);
            return Ok(new
            {
                accessToken ,
                ValidTo ="30min",
                refreshToken,
                refreshTokenExpiration="7 day"
            });
        }


        [HttpPost]
        [Route("refresh")]
        public async Task<IActionResult> Refresh(RefreshTokenRequest tokenApiRequest)
        {
            if (tokenApiRequest is null || tokenApiRequest.AccessToken is null || tokenApiRequest.RefreshToken is null)
                return BadRequest("Invalid client request");

            string accessToken = tokenApiRequest.AccessToken;
            string refreshToken = tokenApiRequest.RefreshToken;

            // استخراج الـ Principal من الـ Access Token القديم
            var principal = _tokenService.GetPrincipalFromExpiredToken(accessToken);
            if (principal == null)
                return BadRequest("Invalid Access Token");

            var username = principal.Identity?.Name;
            var user = _userManager.Users.FirstOrDefault(u => u.UserName == username);

            if (user is null || user.RefreshToken != refreshToken || user.RefreshTokenExpiryTime <= DateTime.Now)
                return BadRequest("Invalid client request");

            // 1. زيادة الـ TokenVersion في الداتا بيز لبطِل أي توكن قديم
            user.TokenVersion += 1;

            // 2. جلب الأدوار المحدثة للمستخدم
            var userRoles = await _userManager.GetRolesAsync(user);

            // 3. بناء الـ Claims الجديدة بالـ TokenVersion المحدث (user.TokenVersion)
            var claims = new List<Claim>
    {
        new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
        new Claim(ClaimTypes.Email, user.Email!),
        new Claim(ClaimTypes.NameIdentifier, user.Id),
        new Claim(ClaimTypes.Name, user.UserName!),
        new Claim(ClaimTypes.Role, String.Join(",", userRoles)),
        new Claim("TokenVersion", user.TokenVersion.ToString()) // ← هنا النسخة المحدثة الصح!
    };

            // 4. توليد Access Token جديد و Refresh Token جديد (Rotation)
            var newAccessToken = _tokenService.GenerateAccessToken(claims);
            var newRefreshToken = _tokenService.GenerateRefreshToken();

            user.RefreshToken = newRefreshToken;
            // user.RefreshTokenExpiryTime = ... (لو حابب تحدث وقت الانتهاء للـ Refresh كمان)

            await _userManager.UpdateAsync(user);

            return Ok(new
            {
                accessToken = newAccessToken,
                ValidTo = "30min",
                refreshToken = newRefreshToken,
                refreshTokenExpiration = "7 day"
            });
        }

        [HttpPost, Authorize]
        [Route("revoke")]


        // api for revoking the refresh token (nake it expired)
        public async Task<IActionResult> Revoke()
        {
            var username = User.Identity.Name;
            var user = _userManager.Users.FirstOrDefault(u => u.UserName == username);
            if (user == null) return BadRequest();
            user.TokenVersion += 1;
            user.RefreshToken = null;
            await _userManager.UpdateAsync(user);
            return NoContent();
        }
        [HttpPost("ResendEmailConfirmation")]
        public async Task<IActionResult> ResendEmailConfirmation(ResendEmailConfirmationRequest resendEmailConfirmationRequest)
        {
          

            var user = await _userManager.FindByNameAsync(resendEmailConfirmationRequest.UserNameOREmail) ?? await _userManager.FindByEmailAsync(resendEmailConfirmationRequest.UserNameOREmail);

            if (user is null)
            {
                return NotFound(new ErrorModelResponse
                {
                    Code = "Invalid Credentials",
                    Description = "Invalid User Name / Email"
                });
            }

            if (user.EmailConfirmed)
            {
               return BadRequest(new ErrorModelResponse
               {
                   Code = "Email Already Confirmed",
                   Description = "Your Email is Already Confirmed"
               });
            }

            // Send Confirmation Mail
            var token = await _userManager.GenerateEmailConfirmationTokenAsync(user);
            var link = Url.Action(nameof(ConfirmEmail), "Account", new { area = "Identity", token, userId = user.Id }, Request.Scheme);

            await _emailSender.SendEmailAsync(user.Email!, "Ecommerce 519 - Resend Confirm Your Email!"
                , $"<h1>Confirm Your Email By Clicking <a href='{link}'>Here</a></h1>");

           return Ok(new
           {
               msg = "Resend Email Confirmation Success"
           });
        }

        [HttpPost("ForgetPassword")]
        public async Task<IActionResult> ForgetPassword(ForgetPasswordRequest forgetPasswordRequest)
        {
           

            var user = await _userManager.FindByNameAsync(forgetPasswordRequest.UserNameOREmail) ?? await _userManager.FindByEmailAsync(forgetPasswordRequest.UserNameOREmail);

            if (user is null)
            {
                return NotFound(new ErrorModelResponse
                {
                    Code = "Invalid Credentials",
                    Description = "Invalid User Name / Email"
                });
            }

            var userOTPs = await _applicationUserOTPRepository.GetAsync(e => e.ApplicationUserId == user.Id);

            var totalOTPs = userOTPs.Count(e => (DateTime.UtcNow - e.CreateAt).TotalHours < 24);

            if (totalOTPs > 3)
            {
                return BadRequest(new ErrorModelResponse
                {
                    Code = "Too many OTP Requests",
                    Description = "You have requested too many OTPs in the last 24 hours. Please try again later."
                });
            }

            var otp = new Random().Next(1000, 9999).ToString(); // 1000 - 9999

            await _applicationUserOTPRepository.AddAsync(new()
            {
                Id = Guid.NewGuid().ToString(),
                ApplicationUserId = user.Id,
                CreateAt = DateTime.UtcNow,
                IsValid = true,
                OTP = otp,
                ValidTo = DateTime.UtcNow.AddDays(1),
            });
            await _applicationUserOTPRepository.CommitAsync();

            await _emailSender.SendEmailAsync(user.Email!, "Ecommerce 519 - Reset Your Password"
                , $"<h1>Use This OTP: {otp} To Reset Your Account. Don't share it.</h1>");

            return CreatedAtAction(nameof(ValidateOTP), new { userId = user.Id });
        }


        [HttpPost("ValidateOTP")]
        public async Task<IActionResult> ValidateOTP(ValidateOTPRequest validateOTPRequest)
        {
            var result = await _applicationUserOTPRepository.GetOneAsync(e => e.ApplicationUserId == validateOTPRequest.ApplicationUserId && e.OTP == validateOTPRequest.OTP && e.IsValid);

            if (result is null)
            {
                return CreatedAtAction(nameof(ValidateOTP), new { userId = validateOTPRequest.ApplicationUserId });
            }

           return CreatedAtAction(nameof(NewPassword), new { userId = validateOTPRequest.ApplicationUserId });
        }


        [HttpPost("NewPassword")]
        public async Task<IActionResult> NewPassword(NewPasswordRequest newPasswordRequest)
        {
            var user = await _userManager.FindByIdAsync(newPasswordRequest.ApplicationUserId);

            if (user is null)
            {
                
                return NotFound(new ErrorModelResponse
                {
                    Code = "Invalid User",
                    Description = "The provided user ID is invalid."
                });
            }

            var token = await _userManager.GeneratePasswordResetTokenAsync(user);

            var result = await _userManager.ResetPasswordAsync(user, token, newPasswordRequest.Password);


            if (!result.Succeeded)
            {
              

                return BadRequest(new ErrorModelResponse
                {
                    Code = "Password Reset Failed",
                    Description = string.Join(", ", result.Errors.Select(e => e.Description))
                });
            }

            return Ok(new
            {
                msg = "Password Reset Successfully"
            });
        }

    } 
} 
