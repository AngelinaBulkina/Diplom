using System.Net;
using System.Net.Mail;

namespace PetShop.Services
{
    public class EmailService
    {
        private readonly IConfiguration _configuration;

        public EmailService(IConfiguration configuration)
        {
            _configuration = configuration;
        }

        public async Task SendPromotionEmailAsync(string toEmail, string toName = "")
        {
            var smtpSettings = _configuration.GetSection("SmtpSettings");
            var server = smtpSettings["Server"];
            var port = int.Parse(smtpSettings["Port"]);
            var senderName = smtpSettings["SenderName"];
            var senderEmail = smtpSettings["SenderEmail"];
            var password = smtpSettings["Password"];
            var useSsl = bool.Parse(smtpSettings["UseSsl"]);

            using var client = new SmtpClient(server, port);
            client.Credentials = new NetworkCredential(senderEmail, password);
            client.EnableSsl = useSsl;
            client.Timeout = 10000;

            var subject = "🔥 Скидки и акции в ZooStore!";
            var body = $@"
                <html>
                <head>
                    <style>
                        body {{ font-family: Arial, sans-serif; }}
                        .container {{ max-width: 600px; margin: 0 auto; padding: 20px; }}
                        .header {{ background: #4CAF50; color: white; padding: 20px; text-align: center; }}
                        .content {{ padding: 20px; }}
                        .discount {{ background: #f8f9fa; padding: 15px; border-radius: 10px; margin: 15px 0; text-align: center; }}
                        .discount-code {{ font-size: 24px; font-weight: bold; color: #4CAF50; }}
                        .footer {{ text-align: center; padding: 15px; color: #666; font-size: 12px; }}
                        .button {{ background: #4CAF50; color: white; padding: 10px 20px; text-decoration: none; border-radius: 5px; display: inline-block; }}
                    </style>
                </head>
                <body>
                    <div class='container'>
                        <div class='header'>
                            <h1>🐾 ZooStore</h1>
                        </div>
                        <div class='content'>
                            <h2>Специальное предложение для вас!</h2>
                            <p>Здравствуйте{(string.IsNullOrEmpty(toName) ? "" : ", " + toName)}! Мы подготовили для вас особые скидки на этой неделе.</p>
                            
                            <div class='discount'>
                                <p>🔥 <strong>Скидка 15%</strong> на все товары для кошек</p>
                                <p>🎉 <strong>Скидка 20%</strong> на корма Premium</p>
                                <p>⭐ <strong>Бесплатная доставка</strong> при заказе от 100 BYN</p>
                            </div>
                            
                            <div class='discount'>
                                <p>Промокод:</p>
                                <div class='discount-code'>ZOOSTORE15</div>
                                <p style='font-size: 12px;'>Действует до конца месяца</p>
                            </div>
                            
                            <p style='text-align: center; margin-top: 30px;'>
                                <a href='https://192.168.0.103:7108/' class='button'>Перейти в каталог</a>
                            </p>
                        </div>
                        <div class='footer'>
                            <p>© 2025 ZooStore. Все права защищены.</p>
                            <p>Вы получили это письмо как клиент нашего магазина.</p>
                        </div>
                    </div>
                </body>
                </html>
            ";

            var mailMessage = new MailMessage
            {
                From = new MailAddress(senderEmail, senderName),
                Subject = subject,
                Body = body,
                IsBodyHtml = true
            };
            mailMessage.To.Add(toEmail);

            await client.SendMailAsync(mailMessage);
        }
    }
}