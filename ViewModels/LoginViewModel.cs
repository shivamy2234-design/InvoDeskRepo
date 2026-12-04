using System.ComponentModel.DataAnnotations;

namespace InvoDesk.ViewModels
{
    public class LoginViewModel
    {
        [Required(ErrorMessage = "Please enter username.")]
        public string Username { get; set; } = string.Empty;

        [Required(ErrorMessage = "Please enter password.")]
        [DataType(DataType.Password)]
        public string Password { get; set; } = string.Empty;
    }
}
