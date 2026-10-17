using System.ComponentModel.DataAnnotations;

namespace Ecommerce519.API.DTOs.Request
{
    public class ForgetPasswordRequest
    {
        [Required]
        public string UserNameOREmail { get; set; } = string.Empty;
    }
}
