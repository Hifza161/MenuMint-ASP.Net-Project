using System.ComponentModel.DataAnnotations;

namespace MenuMint.ViewModels;

public class UserRowVm
{
    public string Id { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Role { get; set; } = string.Empty;
    public bool IsActive { get; set; }
    public bool IsLockedOut { get; set; }
    public List<string> Permissions { get; set; } = new();
    public bool CanModify { get; set; }
}

public class CreateStaffViewModel
{
    [Required, StringLength(80, MinimumLength = 2)]
    [Display(Name = "Full name")]
    public string FullName { get; set; } = string.Empty;

    [Required, EmailAddress]
    public string Email { get; set; } = string.Empty;

    [Required, StringLength(100, MinimumLength = 8), DataType(DataType.Password)]
    [Display(Name = "Temporary password")]
    public string Password { get; set; } = string.Empty;

    public List<string> Permissions { get; set; } = new();
}

public class StaffPermissionsViewModel
{
    public string Id { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public List<string> Permissions { get; set; } = new();
}

public class ResetPasswordViewModel
{
    [Required]
    public string Id { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;

    [Required, StringLength(100, MinimumLength = 8), DataType(DataType.Password)]
    [Display(Name = "New temporary password")]
    public string NewPassword { get; set; } = string.Empty;
}

public class ChangePasswordViewModel
{
    [Required, DataType(DataType.Password)]
    [Display(Name = "Current password")]
    public string CurrentPassword { get; set; } = string.Empty;

    [Required, StringLength(100, MinimumLength = 8), DataType(DataType.Password)]
    [Display(Name = "New password")]
    public string NewPassword { get; set; } = string.Empty;

    [Required, Compare(nameof(NewPassword), ErrorMessage = "Passwords do not match."), DataType(DataType.Password)]
    [Display(Name = "Confirm new password")]
    public string ConfirmPassword { get; set; } = string.Empty;
}

public class SystemStatusViewModel
{
    public string CacheProvider { get; set; } = string.Empty;
    public bool CacheOk { get; set; }
    public long CacheMilliseconds { get; set; }
    public bool DatabaseOk { get; set; }
    public long DatabaseMilliseconds { get; set; }
    public string Environment { get; set; } = string.Empty;
}