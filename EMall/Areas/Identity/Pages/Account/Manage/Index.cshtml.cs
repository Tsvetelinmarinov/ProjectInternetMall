// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.


using EMall.Common.ProfilePictures;
using EMall.Data;
using EMall.Data.Validation;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.ComponentModel.DataAnnotations;
using static EMall.Data.EntityModels.Common.DbConstants.Validation;

namespace EMall.Areas.Identity.Pages.Account.Manage;

public class IndexModel : PageModel
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly SignInManager<ApplicationUser> _signInManager;
    private readonly ProfilePictureStorage _profilePictureStorage;

    public IndexModel(
        UserManager<ApplicationUser> userManager,
        SignInManager<ApplicationUser> signInManager,
        ProfilePictureStorage profilePictureStorage)
    {
        _userManager = userManager;
        _signInManager = signInManager;
        _profilePictureStorage = profilePictureStorage;
    }

    /// <summary>
    ///     This API supports the ASP.NET Core Identity default UI infrastructure and is not intended to be used
    ///     directly from your code. This API may change or be removed in future releases.
    /// </summary>
    public string? Username { get; set; }

    public string? ProfilePictureUrl { get; set; }

    /// <summary>
    ///     This API supports the ASP.NET Core Identity default UI infrastructure and is not intended to be used
    ///     directly from your code. This API may change or be removed in future releases.
    /// </summary>
    [TempData]
    public string? StatusMessage { get; set; }

    /// <summary>
    ///     This API supports the ASP.NET Core Identity default UI infrastructure and is not intended to be used
    ///     directly from your code. This API may change or be removed in future releases.
    /// </summary>
    [BindProperty]
    public InputModel Input { get; set; } = default!;

    /// <summary>
    ///     This API supports the ASP.NET Core Identity default UI infrastructure and is not intended to be used
    ///     directly from your code. This API may change or be removed in future releases.
    /// </summary>
    public class InputModel
    {
        [Required(ErrorMessage = ApplicationUserFirstNameIsRequired)]
        [StringLength(
            ApplicationUserFirstNameMaxLen,
            MinimumLength = ApplicationUserFirstNameMinLen,
            ErrorMessage = ApplicationUserFirstName_InvalidLength
        )]
        [UnicodeName(
            ApplicationUserFirstNameRegExValidator,
            ErrorMessage = ApplicationUserFirstNameShouldStartWithUppercaseLetter
        )]
        [Display(Name = "Име")]
        public string FirstName { get; set; } = default!;

        [Required(ErrorMessage = ApplicationUserLastNameIsRequired)]
        [StringLength(
            ApplicationUserLastNameMaxLen,
            MinimumLength = ApplicationUserLastNameMinLen,
            ErrorMessage = ApplicationUserLastName_InvalidLength
        )]
        [UnicodeName(
            ApplicationUserLastNameRegExValidator,
            ErrorMessage = ApplicationUserLastNameShouldStartWithUppercaseLetter
        )]
        [Display(Name = "Фамилия")]
        public string LastName { get; set; } = default!;

        [Required(ErrorMessage = BirthDateIsRequired)]
        [DataType(DataType.Date)]
        [Display(Name = "Дата на раждане")]
        public DateTime? BirthDate { get; set; }

        [Display(Name = "Профилна снимка")]
        public IFormFile? ProfilePicture { get; set; }

        /// <summary>
        ///     This API supports the ASP.NET Core Identity default UI infrastructure and is not intended to be used
        ///     directly from your code. This API may change or be removed in future releases.
        /// </summary>
        [Phone]
        [Display(Name = "Phone number")]
        public string? PhoneNumber { get; set; }
    }

    private async Task LoadAsync(ApplicationUser user)
    {
        var userName = await _userManager.GetUserNameAsync(user);
        var phoneNumber = await _userManager.GetPhoneNumberAsync(user);

        Username = userName;
        ProfilePictureUrl = user.ProfilePictureUrl;

        Input = new InputModel
        {
            FirstName = user.FirstName ?? string.Empty,
            LastName = user.LastName ?? string.Empty,
            BirthDate = user.BirthDate,
            PhoneNumber = phoneNumber
        };
    }

    public async Task<IActionResult> OnGetAsync()
    {
        var user = await _userManager.GetUserAsync(User);
        if (user == null)
        {
            return NotFound($"Unable to load user with ID '{_userManager.GetUserId(User)}'.");
        }

        await LoadAsync(user);
        return Page();
    }

    public async Task<IActionResult> OnPostAsync()
    {
        var user = await _userManager.GetUserAsync(User);
        if (user == null)
        {
            return NotFound($"Unable to load user with ID '{_userManager.GetUserId(User)}'.");
        }

        if (Input.BirthDate.HasValue && Input.BirthDate.Value.Date > DateTime.Today)
        {
            ModelState.AddModelError("Input.BirthDate", "Датата на раждане не може да бъде в бъдещето.");
        }

        if (string.IsNullOrWhiteSpace(user.ProfilePictureUrl)
            && (Input.ProfilePicture is null || Input.ProfilePicture.Length == 0))
        {
            ModelState.AddModelError("Input.ProfilePicture", "Профилната снимка е задължителна.");
        }

        if (!ModelState.IsValid)
        {
            var attemptedInput = Input;
            await LoadAsync(user);
            Input = attemptedInput;
            return Page();
        }

        string? newProfilePictureUrl = null;

        if (Input.ProfilePicture is not null)
        {
            try
            {
                newProfilePictureUrl = await _profilePictureStorage.SaveAsync(Input.ProfilePicture);
            }
            catch (InvalidDataException)
            {
                ModelState.AddModelError("Input.ProfilePicture", "Something went wrong while uploading the profile picture!");
                var attemptedInput = Input;
                await LoadAsync(user);
                Input = attemptedInput;
                return Page();
            }
        }

        var oldProfilePictureUrl = user.ProfilePictureUrl;
        var phoneNumber = await _userManager.GetPhoneNumberAsync(user);
        user.FirstName = Input.FirstName;
        user.LastName = Input.LastName;
        user.BirthDate = Input.BirthDate;

        if (newProfilePictureUrl is not null)
        {
            user.ProfilePictureUrl = newProfilePictureUrl;
        }

        if (Input.PhoneNumber != phoneNumber)
        {
            user.PhoneNumber = Input.PhoneNumber;
            user.PhoneNumberConfirmed = false;
        }

        var updateResult = await _userManager.UpdateAsync(user);
        if (!updateResult.Succeeded)
        {
            _profilePictureStorage.Delete(newProfilePictureUrl);
            foreach (var error in updateResult.Errors)
            {
                ModelState.AddModelError(string.Empty, error.Description);
            }

            return Page();
        }

        if (newProfilePictureUrl is not null)
        {
            _profilePictureStorage.Delete(oldProfilePictureUrl);
        }

        await _signInManager.RefreshSignInAsync(user);
        StatusMessage = "Your profile has been updated";
        return RedirectToPage();
    }
}
