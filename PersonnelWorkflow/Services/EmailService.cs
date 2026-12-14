using MailKit.Net.Smtp;
using MimeKit;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace PersonnelWorkflow.Services
{
    public class EmailService
    {
        private readonly IConfiguration _configuration;
        private readonly ILogger<EmailService> _logger;

        public EmailService(IConfiguration configuration, ILogger<EmailService> logger)
        {
            _configuration = configuration;
            _logger = logger;
        }

        public bool SendEmail(string fromName, string fromEmail, List<(string toName, string toEmail)> recipients, string subject, string textContent, string htmlContent)
        {
            try
            {
                // 建立郵件
                var message = new MimeMessage();

                // 添加寄件者
                message.From.Add(new MailboxAddress(fromName, fromEmail));

                // 添加收件者
                foreach (var recipient in recipients)
                {
                    message.To.Add(new MailboxAddress(recipient.toName, recipient.toEmail));
                }

                // 設定郵件標題
                message.Subject = subject;

                // 使用 BodyBuilder 建立郵件內容
                var bodyBuilder = new BodyBuilder
                {
                    TextBody = textContent,
                    HtmlBody = htmlContent
                };

                // 設定郵件內容
                message.Body = bodyBuilder.ToMessageBody();

                _logger.LogInformation("準備發送郵件：{Subject}", subject);

                // 使用 MailKit 發送郵件
                using (var client = new SmtpClient())
                {
                    // 郵件伺服器設定（來自 appsettings 的 Smtp 區段）
                    var hostUrl = _configuration["Smtp:Host"];
                    var port = _configuration.GetValue<int>("Smtp:Port");
                    var useSsl = _configuration.GetValue<bool>("Smtp:UseSsl");

                    _logger.LogInformation("連接 SMTP 伺服器：{Host}:{Port}", hostUrl, port);

                    // 連接 Mail Server
                    client.Connect(hostUrl, port, useSsl);

                    if (!client.IsConnected)
                    {
                        _logger.LogWarning("連接 SMTP 伺服器失敗：{Host}", hostUrl);
                        return false;
                    }

                    client.Send(message);
                    _logger.LogInformation("郵件發送成功：{Subject}", subject);

                    client.Disconnect(true);

                    return true;
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "發送郵件失敗：{Subject}", subject);
                return false;
            }
        }
    }
}
