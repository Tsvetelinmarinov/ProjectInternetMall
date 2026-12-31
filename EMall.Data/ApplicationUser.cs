using EMall.Data.Validation;
using Microsoft.AspNetCore.Identity;
using System.ComponentModel.DataAnnotations;
using static EMall.Data.EntityModels.Common.DbConstants.Validation;

namespace EMall.Data
{
    // Add profile data for application users by adding properties to the ApplicationUser class.
    // This ApplicationUser should not be here, but if i move it i will brake the app.
    public class ApplicationUser : IdentityUser
    {
        /// <summary>
        /// Gets or sets the user's first name.
        /// </summary>
        [StringLength(
            ApplicationUserFirstNameMaxLen,
            MinimumLength = ApplicationUserFirstNameMinLen,
            ErrorMessage = ApplicationUserFirstName_InvalidLength
         )]
        [UnicodeName(
            ApplicationUserFirstNameRegExValidator,
            ErrorMessage = ApplicationUserFirstNameShouldStartWithUppercaseLetter
        )]
        [PersonalData]
        public string? FirstName { get; set; }

        /// <summary>
        /// Gets or sets the user's last name.
        /// </summary>
        [StringLength(
            ApplicationUserLastNameMaxLen,
            MinimumLength = ApplicationUserLastNameMinLen,
            ErrorMessage = ApplicationUserLastName_InvalidLength
        )]
        [UnicodeName(
            ApplicationUserLastNameRegExValidator,
            ErrorMessage = ApplicationUserLastNameShouldStartWithUppercaseLetter
        )]
        [PersonalData]
        public string? LastName { get; set; }

        public DateTime? BirthDate { get; set; }

        /// <summary>
        /// Gets or sets the URL of the user's profile picture.
        /// </summary>
        [Url]
        public string? ProfilePictureUrl { get; set; }
    }
}