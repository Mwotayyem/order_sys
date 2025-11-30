using DocumentFormat.OpenXml.Wordprocessing;
using Microsoft.Extensions.Configuration;
using System;
using System.Net.Http;
using System.Net.Mail;
using System.Text;
using System.Threading.Tasks;

namespace MCE_Electronic_Orders.Models
{
    public class EmailHelper
    {
        private readonly IConfiguration _configuration;

        public EmailHelper(IConfiguration configuration)
        {
            _configuration = configuration;
        }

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
            // Get SMS API URL from appsettings.json
            var smsApiUrl = _configuration["SmsSettings:ApiUrl"];
            var smsEnabled = _configuration.GetValue<bool>("SmsSettings:Enabled", true);

            if (!smsEnabled || string.IsNullOrEmpty(smsApiUrl))
            {
                return false;
            }

            using HttpClient http = new HttpClient();
            var content = new StringContent("", Encoding.UTF8, "application/json");
            var response = await http.PostAsync($"{smsApiUrl}?MobNo={mobileNum}&Message={msg}", content);

            return response.StatusCode == System.Net.HttpStatusCode.OK;
        }

    }
}
