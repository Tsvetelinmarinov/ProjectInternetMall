using EMall.Common.SmtpConfiguration;
using EMall.Data;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.UI.Services;
using Microsoft.Extensions.Options;

namespace EMall.Common.EmailSender
{
    /// <summary>
    /// Sends account confirmation email messages.
    /// </summary>
    /// <param name="smtpOptions">The SMTP server configuration options.</param>
    public class EmailSenderX(IOptions<SMTPConfiguration> smtpOptions) : IEmailSender
    {
        // SMTP mail server configuration options
        private readonly SMTPConfiguration _smtpConfig = smtpOptions.Value;


        /// <summary>
        /// Sends an email asynchronously.
        /// </summary>
        /// <param name="email">The recipient's email address.</param>
        /// <param name="subject">The email subject.</param>
        /// <param name="htmlMessage">The HTML content of the email.</param>
        /// <returns>A task that represents the asynchronous email operation.</returns>
        /// <exception cref="NotImplementedException">The email operation is not implemented.</exception>
        public Task SendEmailAsync(string email, string subject, string htmlMessage)
        {
            throw new NotImplementedException();
        }
    }
}