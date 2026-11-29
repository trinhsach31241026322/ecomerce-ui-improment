using System.Net;
using System.Net.Mail;
using System.Text;

namespace _31241026322_SachThiPhuongTrinh.Extension;

public class EmailServiceNew
{
    public static async Task<bool> SendMailGoogleSmtp(
        string from, string to, string subject, string body, string gmailSend, string gmailPassword)
    {
        using var client = new SmtpClient("smtp.gmail.com", 587)
        {
            Credentials = new NetworkCredential(gmailSend, gmailPassword),
            EnableSsl = true
        };
        return await SendMail(from, to, subject, body, client);
    }

    public static async Task<bool> SendMail(
        string from, string to, string subject, string body, SmtpClient client)
    {
        try
        {
            using var message = new MailMessage(from, to, subject, body)
            {
                BodyEncoding = Encoding.UTF8,
                SubjectEncoding = Encoding.UTF8,
                IsBodyHtml = true
            };
            message.ReplyToList.Add(new MailAddress(from));
            message.Sender = new MailAddress(from);

            await client.SendMailAsync(message);
            return true;
        }
        catch (Exception ex) when (ex is SmtpException or FormatException or ArgumentException or InvalidOperationException)
        {
            Console.WriteLine($"Email delivery failed: {ex.GetType().Name}");
            return false;
        }
    }
}
