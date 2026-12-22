using System.Security.Claims;
using MenuMint.Authorization;
using MenuMint.Models;
using MenuMint.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace MenuMint.Controllers;

// Accounts and admin staff. Every action needs the "users.manage" permission.
[Authorize(Roles = "Admin")]                 // must be an admin
[Authorize(Policy = Policies.ManageUsers)]   // and also hold the permission
public class AdminUsersController : Controller
{
    private readonly UserManager<ApplicationUser> _users;
    private readonly IConfiguration _config;
    private readonly ILogger<AdminUsersController> _logger;

    public AdminUsersController(UserManager<ApplicationUser> users, IConfiguration config,
        ILogger<AdminUsersController> logger)
    {
        _users = users;
        _config = config;
        _logger = logger;
    }

    private string ActorId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;
    private List<string> ActorPermissions => User.FindAll(AppClaims.Permission).Select(c => c.Value).ToList();

    private bool IsMainAdmin(ApplicationUser u) =>
        string.Equals(u.Email, _config["Admin:Email"] ?? "admin@menumint.com", StringComparison.OrdinalIgnoreCase);

    private async Task<List<string>> PermissionsOfAsync(ApplicationUser u) =>
        (await _users.GetClaimsAsync(u)).Where(c => c.Type == AppClaims.Permission).Select(c => c.Value).ToList();

    private async Task<bool> CanModifyAsync(ApplicationUser target) =>
        AdminAccessRules.CanModify(ActorId, ActorPermissions, target.Id,
            await PermissionsOfAsync(target), IsMainAdmin(target));

    public async Task<IActionResult> Index()
    {
        var rows = new List<UserRowVm>();
        foreach (var u in await _users.Users.OrderByDescending(u => u.CreatedAt).ToListAsync())
        {
            var permissions = await PermissionsOfAsync(u);
            rows.Add(new UserRowVm
            {
                Id = u.Id,
                FullName = u.FullName,
                Email = u.Email ?? "",
                Role = (await _users.GetRolesAsync(u)).FirstOrDefault() ?? "-",
                IsActive = u.IsActive,
                IsLockedOut = await _users.IsLockedOutAsync(u),
                Permissions = permissions,
                CanModify = AdminAccessRules.CanModify(ActorId, ActorPermissions, u.Id, permissions, IsMainAdmin(u))
            });
        }
        return View(rows);
    }

    // ---------- NEW STAFF ----------
    [HttpGet]
    public IActionResult Create() => View(new CreateStaffViewModel());

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(CreateStaffViewModel model)
    {
        if (!ModelState.IsValid) return View(model);

        var user = new ApplicationUser
        {
            UserName = model.Email,
            Email = model.Email,
            FullName = model.FullName.Trim(),
            EmailConfirmed = true,
            IsActive = true
        };

        var result = await _users.CreateAsync(user, model.Password);
        if (result.Succeeded)
        {
            result = await _users.AddToRoleAsync(user, AppRoles.Admin);
            if (result.Succeeded)
                result = await _users.AddClaimsAsync(user, AdminAccessRules
                    .Grantable(model.Permissions, ActorPermissions)
                    .Select(p => new Claim(AppClaims.Permission, p)));

            if (!result.Succeeded) await _users.DeleteAsync(user);   // no half-created staff accounts
        }

        if (!result.Succeeded)
        {
            foreach (var e in result.Errors) ModelState.AddModelError(string.Empty, e.Description);
            return View(model);
        }

        _logger.LogInformation("Admin {Admin} created staff {Staff}.", User.Identity?.Name, user.Email);
        TempData["Success"] = $"✅ {user.FullName} can now sign in.";
        return RedirectToAction(nameof(Index));
    }

    // ---------- PERMISSIONS ----------
    [HttpGet]
    public async Task<IActionResult> Permissions(string id)
    {
        var user = await _users.FindByIdAsync(id);
        if (user is null || !await _users.IsInRoleAsync(user, AppRoles.Admin)) return NotFound();
        if (!await CanModifyAsync(user)) return Forbid();

        return View(new StaffPermissionsViewModel
        {
            Id = user.Id,
            FullName = user.FullName,
            Permissions = await PermissionsOfAsync(user)
        });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Permissions(StaffPermissionsViewModel model)
    {
        var user = await _users.FindByIdAsync(model.Id);
        if (user is null || !await _users.IsInRoleAsync(user, AppRoles.Admin)) return NotFound();
        if (!await CanModifyAsync(user)) return Forbid();

        var old = (await _users.GetClaimsAsync(user)).Where(c => c.Type == AppClaims.Permission).ToList();
        var wanted = AdminAccessRules.Grantable(model.Permissions, ActorPermissions)
            .Select(p => new Claim(AppClaims.Permission, p));

        var result = await _users.RemoveClaimsAsync(user, old);
        if (result.Succeeded) result = await _users.AddClaimsAsync(user, wanted);

        if (result.Succeeded) TempData["Success"] = $"✅ Permissions of {user.FullName} saved.";
        else TempData["Error"] = "⚠️ Could not save the permissions.";
        return RedirectToAction(nameof(Index));
    }

    // ---------- PASSWORD RESET ----------
    [HttpGet]
    public async Task<IActionResult> ResetPassword(string id)
    {
        var user = await _users.FindByIdAsync(id);
        if (user is null) return NotFound();
        if (!await CanModifyAsync(user)) return Forbid();

        return View(new ResetPasswordViewModel { Id = user.Id, Email = user.Email ?? "" });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> ResetPassword(ResetPasswordViewModel model)
    {
        var user = await _users.FindByIdAsync(model.Id);
        if (user is null) return NotFound();
        if (!await CanModifyAsync(user)) return Forbid();

        model.Email = user.Email ?? "";
        if (!ModelState.IsValid) return View(model);

        // Also changes the security stamp, which signs the person out everywhere
        var token = await _users.GeneratePasswordResetTokenAsync(user);
        var result = await _users.ResetPasswordAsync(user, token, model.NewPassword);
        if (!result.Succeeded)
        {
            foreach (var e in result.Errors) ModelState.AddModelError(string.Empty, e.Description);
            return View(model);
        }

        _logger.LogInformation("Admin {Admin} reset the password of {User}.", User.Identity?.Name, user.Email);
        TempData["Success"] = $"✅ Password of {user.Email} was reset.";
        return RedirectToAction(nameof(Index));
    }

    // ---------- UNLOCK ----------
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Unlock(string id)
    {
        var user = await _users.FindByIdAsync(id);
        if (user is null) return NotFound();
        if (!await CanModifyAsync(user)) return Forbid();

        await _users.SetLockoutEndDateAsync(user, null);
        await _users.ResetAccessFailedCountAsync(user);
        TempData["Success"] = $"🔓 {user.Email} can sign in again.";
        return RedirectToAction(nameof(Index));
    }

    // ---------- STAFF ON / OFF ----------
    // Owners are switched on the Restaurants page, so their menu goes offline at the same time.
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleStaff(string id)
    {
        var user = await _users.FindByIdAsync(id);
        if (user is null || !await _users.IsInRoleAsync(user, AppRoles.Admin)) return NotFound();
        if (!await CanModifyAsync(user)) return Forbid();

        user.IsActive = !user.IsActive;
        var result = await _users.UpdateAsync(user);
        if (result.Succeeded && !user.IsActive) await _users.UpdateSecurityStampAsync(user);

        if (result.Succeeded)
            TempData["Success"] = user.IsActive ? $"✅ {user.FullName} is active." : $"⏸️ {user.FullName} was deactivated.";
        else TempData["Error"] = "⚠️ Could not update the account.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteStaff(string id)
    {
        var user = await _users.FindByIdAsync(id);
        if (user is null || !await _users.IsInRoleAsync(user, AppRoles.Admin)) return NotFound();
        if (!await CanModifyAsync(user)) return Forbid();

        var result = await _users.DeleteAsync(user);
        if (result.Succeeded) TempData["Success"] = $"🗑️ {user.FullName} was removed.";
        else TempData["Error"] = "⚠️ Could not remove the account.";
        return RedirectToAction(nameof(Index));
    }
}