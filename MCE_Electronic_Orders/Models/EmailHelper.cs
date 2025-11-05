using DocumentFormat.OpenXml.Wordprocessing;
using System;
using System.Net.Http;
using System.Net.Mail;
using System.Text;
using System.Threading.Tasks;

namespace MCE_Electronic_Orders.Models
{
    public class EmailHelper
    {
        public bool SendEmailTwoFactorCode(string userEmail, string code)
        {
            MailMessage mailMessage = new MailMessage();
            mailMessage.From = new MailAddress("ra.rousan@gmail.com");
            mailMessage.To.Add(new MailAddress(userEmail));


            mailMessage.Subject = "Two Factor Code";
            mailMessage.IsBodyHtml = true;
            mailMessage.Body = code;

            SmtpClient client = new SmtpClient();
            client.Credentials = new System.Net.NetworkCredential("ra.rousan@gmail.com", "P#######");
            client.Host = "smtp.gmail.net";
            client.Port = 587;

            try
            {
                client.Send(mailMessage);
                return true;
            }
            catch (Exception ex)
            {
                // log exception
            }
            return false;
        }

        public bool SendEmail(string userEmail, string confirmationLink)
        {
            MailMessage mailMessage = new MailMessage();
            mailMessage.From = new MailAddress("ra.rousan@gmail.com");
            mailMessage.To.Add(new MailAddress(userEmail));


            mailMessage.Subject = "Confirm your email";
            mailMessage.IsBodyHtml = true;
            mailMessage.Body = confirmationLink;

            SmtpClient client = new SmtpClient();
            client.Credentials = new System.Net.NetworkCredential("ra.rousan@gmail.com", "P#######");
            client.Host = "smtp.gmail.net";
            client.Port = 587;

            try
            {
                client.Send(mailMessage);
                return true;
            }
            catch (Exception ex)
            {
                // log exception
            }
            return false;
        }

        public bool SendEmailPasswordReset(string userEmail, string link)
        {
            MailMessage mailMessage = new MailMessage();
            mailMessage.From = new MailAddress("ra.rousan@gmail.com");
            mailMessage.To.Add(new MailAddress(userEmail));

            mailMessage.Subject = "Password Reset";
            mailMessage.IsBodyHtml = true;
            mailMessage.Body = link;

            SmtpClient client = new SmtpClient();
            client.Credentials = new System.Net.NetworkCredential("ra.rousan@gmail.com", "P#######");
            client.Host = "smtp.gmail.net";
            client.Port = 587;

            try
            {
                client.Send(mailMessage);
                return true;
            }
            catch (Exception ex)
            {
                // log exception
            }
            return false;
        }

        public async Task<bool> SendSMSPasswordReset(string mobileNum, string msg)
        {
            using HttpClient http = new HttpClient();
            var content = new StringContent("", Encoding.UTF8, "application/json");
            var response = await http.PostAsync($"http://192.168.30.80:82/SendSMS?MobNo={mobileNum}&Message={msg}", content);

            return response.StatusCode == System.Net.HttpStatusCode.OK;
        }

    }
}
