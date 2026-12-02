using System.ComponentModel.DataAnnotations;

namespace MDMS.Web.ViewModels.Auth;

public sealed class LoginViewModel
{
    [Required(ErrorMessage = "Enter your user ID or email.")]
    [Display(Name = "User ID or email")]
    public string UserId { get; set; } = string.Empty;

    [Required(ErrorMessage = "Enter your password.")]
    [DataType(DataType.Password)]
    public string Password { get; set; } = string.Empty;

    [Display(Name = "Remember me")]
    public bool RememberMe { get; set; }
}

public sealed class ForgotPasswordViewModel
{
    [Required(ErrorMessage = "Enter your email address.")]
    [EmailAddress(ErrorMessage = "Enter a valid email address.")]
    public string Email { get; set; } = string.Empty;
}

public sealed class CheckEmailViewModel
{
    public string Email { get; set; } = string.Empty;
}
