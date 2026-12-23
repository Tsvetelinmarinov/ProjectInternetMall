using EMall.Common.SmtpConfiguration;
using EMall.Exceptions;
using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.AspNetCore.Identity.UI.Services;
using Microsoft.Extensions.Options;
using MimeKit;
using System.Diagnostics;
using static EMall.Constants.WebConstants.Common;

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
        public async Task SendEmailAsync(string email, string subject, string htmlMessage)
        {
            // Validate the SMTP core configuration data
            this.ValidateCoreSMTPData();

            // Validate the core email data from outside.
            this.ValidateCoreEmailData(email, subject, htmlMessage);

            // Create new email message and configure it.
            var mail = new MimeMessage();

            mail.From.Add(
                new MailboxAddress(this._smtpConfig.FromName, this._smtpConfig.FromEmail!)
            );

            mail.To.Add(MailboxAddress.Parse(email));
            mail.Subject = subject;

            mail.Body = new BodyBuilder
            {
                HtmlBody = htmlMessage
            }.ToMessageBody();

            // Create SMTP client to send emails with confirmation
            // links via Google Gmail.
            var client = new SmtpClient();

            // Connect to the Gmail SMTP server for email sending.
            await client.ConnectAsync(
                this._smtpConfig.Host!,
                this._smtpConfig.Port,
                SecureSocketOptions.StartTls
            );

            // Authenticate in Gmail.
            await client.AuthenticateAsync(
                this._smtpConfig.Username!,
                this._smtpConfig.Password!
            );

            // Send the email
            await client.SendAsync(new SmtpSendRequest(mail));

            // Disconnect from Gmail.
            await client.DisconnectAsync(true);
        }

        #region Private Helpers

        /// <summary>
        /// Validates the required core SMTP configuration data.
        /// </summary>
        /// <exception cref="WebException">The SMTP host, username, password, from name, or from email is missing or invalid.</exception>
        private void ValidateCoreSMTPData() 
        {
            // Check the SMTP port, username, password,
            // from name and from email values.
            bool containsInvalidData
                = string.IsNullOrWhiteSpace(this._smtpConfig.Host) ||
                  string.IsNullOrWhiteSpace(this._smtpConfig.Username) ||
                  string.IsNullOrWhiteSpace(this._smtpConfig.Password) ||
                  string.IsNullOrWhiteSpace(this._smtpConfig.FromName) ||
                  string.IsNullOrWhiteSpace(this._smtpConfig.FromEmail);

            if (containsInvalidData)
            {
                throw new WebException(SMTPInvalidData);
            }
        }

        /// <summary>
        /// Validates the core data required to send an email.
        /// </summary>
        /// <param name="email">The recipient email address.</param>
        /// <param name="subject">The email subject.</param>
        /// <param name="htmlMessage">The HTML email message.</param>
        /// <exception cref="WebException">Thrown when the email address, subject, or HTML message is empty or contains only whitespace.</exception>
#pragma warning disable CA1822 // Mark members as static.
        private void ValidateCoreEmailData(string email, string subject, string htmlMessage)
        {
            bool hasInvalidData
                = string.IsNullOrWhiteSpace(email) ||
                  string.IsNullOrWhiteSpace(subject) ||
                  string.IsNullOrWhiteSpace(htmlMessage);

            if (hasInvalidData)
            {
                throw new WebException(InvalidEmailCoreData);
            }
        }
#pragma warning restore CA1822 // Mark members as static
    }

        #endregion
}