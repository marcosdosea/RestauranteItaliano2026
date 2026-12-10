using System.Globalization;
using System.Net;
using System.Net.Mail;
using Microsoft.AspNetCore.Identity.UI.Services;
using System.Text.RegularExpressions;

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
        private readonly ILogger<EmailSender> logger;
        private readonly IHostEnvironment ambiente;

        public EmailSender(IConfiguration configuration, ILogger<EmailSender> logger, IHostEnvironment ambiente)
        {
            this.configuration = configuration;
            this.logger = logger;
            this.ambiente = ambiente;
        }

        /// <summary>
        /// Envia uma mensagem em HTML para o endereço informado
        /// </summary>
        /// <exception cref="InvalidOperationException">Quando o SMTP não está configurado</exception>
        public async Task SendEmailAsync(string email, string subject, string htmlMessage)
        {
            var servidor = configuration["Smtp:Host"];
            var remetente = configuration["Smtp:From"];
            var usuario = configuration["Smtp:Username"];
            
            logger.LogInformation("E-mail para {Email} | assunto: {Assunto} | Host={Host} From={From} Username={Usuario} SenhaPreenchida={Senha}",
                email, subject, servidor, remetente, usuario, !string.IsNullOrWhiteSpace(configuration["Smtp:Password"]));

            if (ambiente.IsDevelopment())
            {
                var link = Regex.Match(htmlMessage, "href=['\"]([^'\"]+)['\"]");
                if (link.Success)
                {
                    logger.LogWarning("LINK DO E-MAIL (somente Development): {link}", WebUtility.HtmlEncode(link.Groups[1].Value));
                }
            }

            if (string.IsNullOrWhiteSpace(servidor) || string.IsNullOrWhiteSpace(remetente))
            {
                throw new InvalidOperationException("O envio de e-mail não está configurado (seção Smtp do appsettings.json).");
            }

            var porta = int.TryParse(configuration["Smtp:Port"], NumberStyles.Integer, CultureInfo.InvariantCulture, out var portaConfigurada)
                ? portaConfigurada
                : PortaPadrao;

            try
            {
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
                    Credentials = new NetworkCredential(usuario, configuration["Smtp:Password"])
                };

                await cliente.SendMailAsync(mensagem);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Falha ao enviar e-mail para {email}.", email);
                throw;
            }
        }
    }
}
