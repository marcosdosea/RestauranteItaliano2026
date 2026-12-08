using System.Globalization;
using System.Net;
using System.Net.Mail;
using Microsoft.AspNetCore.Identity.UI.Services;

namespace RestauranteWeb.Helpers
{
    /// <summary>
    /// Envia e-mails pelo servidor SMTP configurado na seção "Smtp" do appsettings.json,
    /// como no projeto Biblioteca do professor. O usuário e a senha não ficam no repositório:
    /// cada um configura os seus com "dotnet user-secrets".
    /// </summary>
    public class EmailSender : IEmailSender
    {
        private const int PortaPadrao = 587;

        private readonly IConfiguration configuration;

        public EmailSender(IConfiguration configuration)
        {
            this.configuration = configuration;
        }

        /// <summary>
        /// Envia uma mensagem em HTML para o endereço informado
        /// </summary>
        /// <exception cref="InvalidOperationException">Quando o SMTP não está configurado</exception>
        public async Task SendEmailAsync(string email, string subject, string htmlMessage)
        {
            var servidor = configuration["Smtp:Host"];
            var remetente = configuration["Smtp:From"];

            if (string.IsNullOrWhiteSpace(servidor) || string.IsNullOrWhiteSpace(remetente))
            {
                throw new InvalidOperationException("O envio de e-mail não está configurado (seção Smtp do appsettings.json).");
            }

            var porta = int.TryParse(configuration["Smtp:Port"], NumberStyles.Integer, CultureInfo.InvariantCulture, out var portaConfigurada)
                ? portaConfigurada
                : PortaPadrao;

            using var mensagem = new MailMessage
            {
                From = new MailAddress(remetente, configuration["Smtp:FromName"] ?? "Restaurante Italiano"),
                Subject = subject,
                Body = htmlMessage,
                IsBodyHtml = true
            };
            mensagem.To.Add(email);

            using var cliente = new SmtpClient(servidor, porta)
            {
                EnableSsl = true,
                Credentials = new NetworkCredential(configuration["Smtp:Username"], configuration["Smtp:Password"])
            };

            await cliente.SendMailAsync(mensagem);
        }
    }
}
