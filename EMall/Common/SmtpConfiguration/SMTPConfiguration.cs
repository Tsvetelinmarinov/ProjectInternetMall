namespace EMall.Common.SmtpConfiguration
{
    /// <summary>
    /// Represents the configuration settings for an SMTP mail service.
    /// </summary>
    public class SMTPConfiguration
    {
        /// <summary>
        /// Gets or sets the SMTP server host name or address.
        /// </summary>
        public string? Host { get; set; }

        /// <summary>
        /// Gets or sets the port number.
        /// </summary>
        public short Port { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether SSL is used for SMTP connections.
        /// </summary>
        public bool EnableSsl { get; set; }

        /// <summary>
        /// Gets or sets the sender email address used for SMTP messages.
        /// </summary>
        public string? FromEmail { get; set; }

        /// <summary>
        /// Gets or sets the sender display name.
        /// </summary>
        public string? FromName { get; set; }

        /// <summary>
        /// Gets or sets the username.
        /// </summary>
        public string? Username { get; set; }

        /// <summary>
        /// Gets or sets the password.
        /// </summary>
        public string? Password { get; set; }
    }
}