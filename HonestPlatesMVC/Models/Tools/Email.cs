using System.Net.Mail;

namespace HonestPlatesMVC.Models.Tools
{
    // Sends the site's emails (the verification code and the reservation notices) through Temple's mail server.
    // Every email is an HTML message. A new MailMessage is built for each call, so one Email object
    // can send several emails without the recipients piling up.
    // Uses System.Net.Mail (Microsoft Docs: SmtpClient, MailMessage); not in the textbooks.
    public class Email
    {
        private const string TempleMailServer = "smtp.temple.edu";

        // Sends one HTML email. Throws an exception if it can't be sent, so the caller can show a message.
        public void Send(string toAddress, string fromAddress, string subject, string htmlBody)
        {
            MailMessage message = new MailMessage();
            message.To.Add(new MailAddress(toAddress));
            message.From = new MailAddress(fromAddress);
            message.Subject = subject;
            message.Body = htmlBody;
            message.IsBodyHtml = true;

            SmtpClient server = new SmtpClient(TempleMailServer);
            server.Send(message);
        }
    }
}
