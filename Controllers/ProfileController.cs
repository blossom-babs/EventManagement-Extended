using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using VirtualEventTicketingSystem.Models;
using VirtualEventTicketingSystem.Models.ViewModels;

namespace VirtualEventTicketingSystem.Controllers
{
    [Authorize]
    public class ProfileController : Controller
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly SignInManager<ApplicationUser> _signInManager;

        public ProfileController(UserManager<ApplicationUser> userManager, SignInManager<ApplicationUser> signInManager)
        {
            _userManager = userManager;
            _signInManager = signInManager;
        }

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null)
            {
                return RedirectToAction("Login", "Account");
            }

            var model = new ProfileViewModel
            {
                FullName = user.FullName,
                Email = user.Email ?? string.Empty,
                PhoneNumber = user.PhoneNumber,
                DateOfBirth = user.DateOfBirth,
                ProfilePictureUrl = user.ProfilePictureUrl,
                UserName = user.UserName ?? string.Empty
            };

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Index(ProfileViewModel model, IFormFile? profilePicture)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null)
            {
                return RedirectToAction("Login", "Account");
            }

            if (ModelState.IsValid)
            {
                bool usernameChanged = false;
                
                // Update username if it has changed
                if (!string.IsNullOrEmpty(model.UserName) && user.UserName != model.UserName)
                {
                    usernameChanged = true;
                    
                    // Check if new username is already taken
                    var existingUser = await _userManager.FindByNameAsync(model.UserName);
                    if (existingUser != null && existingUser.Id != user.Id)
                    {
                        ModelState.AddModelError("UserName", "This username is already taken.");
                        TempData["Error"] = "This username is already taken.";
                        model.UserName = user.UserName ?? string.Empty;
                        model.Email = user.Email ?? string.Empty;
                        model.ProfilePictureUrl = user.ProfilePictureUrl;
                        return View(model);
                    }

                    // Update username
                    var setUserNameResult = await _userManager.SetUserNameAsync(user, model.UserName);
                    if (!setUserNameResult.Succeeded)
                    {
                        foreach (var error in setUserNameResult.Errors)
                        {
                            ModelState.AddModelError("UserName", error.Description);
                            if (string.IsNullOrEmpty(TempData["Error"]?.ToString()))
                            {
                                TempData["Error"] = error.Description;
                            }
                        }
                        model.UserName = user.UserName ?? string.Empty;
                        model.Email = user.Email ?? string.Empty;
                        model.ProfilePictureUrl = user.ProfilePictureUrl;
                        return View(model);
                    }
                }

                user.FullName = model.FullName;
                user.PhoneNumber = model.PhoneNumber;
                user.DateOfBirth = model.DateOfBirth.Kind == DateTimeKind.Unspecified 
                    ? DateTime.SpecifyKind(model.DateOfBirth, DateTimeKind.Utc) 
                    : model.DateOfBirth.ToUniversalTime();

                // Handle profile picture upload
                if (profilePicture != null && profilePicture.Length > 0)
                {
                    // Validate file size (5MB max)
                    if (profilePicture.Length > 5 * 1024 * 1024)
                    {
                        ModelState.AddModelError("", "Profile picture must be less than 5MB.");
                        return View(model);
                    }

                    // Validate file type
                    var allowedExtensions = new[] { ".jpg", ".jpeg", ".png", ".gif", ".webp" };
                    var fileExtension = Path.GetExtension(profilePicture.FileName).ToLowerInvariant();
                    if (!allowedExtensions.Contains(fileExtension))
                    {
                        ModelState.AddModelError("", "Only JPEG, PNG, GIF, and WebP formats are supported.");
                        return View(model);
                    }

                    var uploadsFolder = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "uploads");
                    if (!Directory.Exists(uploadsFolder))
                    {
                        Directory.CreateDirectory(uploadsFolder);
                    }

                    // Delete old profile picture if exists
                    if (!string.IsNullOrEmpty(user.ProfilePictureUrl))
                    {
                        var oldFilePath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", user.ProfilePictureUrl.TrimStart('/'));
                        if (System.IO.File.Exists(oldFilePath))
                        {
                            System.IO.File.Delete(oldFilePath);
                        }
                    }

                    var uniqueFileName = $"{user.Id}_{Guid.NewGuid()}{fileExtension}";
                    var filePath = Path.Combine(uploadsFolder, uniqueFileName);

                    using (var stream = new FileStream(filePath, FileMode.Create))
                    {
                        await profilePicture.CopyToAsync(stream);
                    }

                    user.ProfilePictureUrl = $"/uploads/{uniqueFileName}";
                }

                var result = await _userManager.UpdateAsync(user);
                if (result.Succeeded)
                {
                    // If username was changed, refresh the sign-in cookie to update the current session
                    if (usernameChanged)
                    {
                        await _signInManager.RefreshSignInAsync(user);
                    }
                    
                    TempData["Success"] = "Your profile has been updated successfully.";
                    return RedirectToAction("Index");
                }
                else
                {
                    foreach (var error in result.Errors)
                    {
                        if (error.Description.Contains("phone number") || error.Description.Contains("PhoneNumber"))
                        {
                            ModelState.AddModelError("PhoneNumber", error.Description);
                            TempData["Error"] = error.Description;
                        }
                        else
                        {
                            ModelState.AddModelError("", error.Description);
                            if (string.IsNullOrEmpty(TempData["Error"]?.ToString()))
                            {
                                TempData["Error"] = error.Description;
                            }
                        }
                    }
                }
            }

            // Reload model data if update failed
            model.UserName = user.UserName ?? string.Empty;
            model.Email = user.Email ?? string.Empty;
            model.ProfilePictureUrl = user.ProfilePictureUrl;
            return View(model);
        }
    }
}

