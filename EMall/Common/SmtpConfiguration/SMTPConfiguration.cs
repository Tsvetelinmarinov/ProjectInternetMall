namespace EMall.Common.SmtpConfiguration
{
    /// <summary>
    /// Represents the configuration settings for an SMTP mail service.
    /// </summary>
    public class SMTPConfiguration
    {
        public string? Host { get; set; }
        public short Port { get; set; }
        public bool EnableSsl { get; set; }
        public string? FromEmail { get; set; }
        public string? FromName { get; set; }
        public string? Username { get; set; }
        public string? Password { get; set; }
    }
}