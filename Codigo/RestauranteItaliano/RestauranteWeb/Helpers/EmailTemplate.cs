using System.Text.Encodings.Web;

namespace RestauranteWeb.Helpers
{
    /// <summary>
    /// Modelos de e-mail no estilo do site (papel de algodão, tinta preta e vermelho pomodoro).
    /// Usa só estilos inline e tabelas, porque os clientes de e-mail ignoram o site.css.
    /// </summary>
    public static class EmailTemplate
    {
        // Cores do site.css
        private const string Papel = "#f3eada";
        private const string Cartao = "#fffcf7";
        private const string Tinta = "#1c1a17";
        private const string TintaSuave = "#4a443c";
        private const string TintaClara = "#6a6357";
        private const string Linha = "#d8ccba";
        private const string Pomodoro = "#a8371f";

        private const string FonteSerifa = "'Instrument Serif', Georgia, 'Times New Roman', serif";
        private const string FonteTexto = "'Instrument Sans', 'Segoe UI', Arial, sans-serif";

        /// <summary>
        /// E-mail de confirmação de cadastro. O primeiro href é o do botão (o EmailSender de diagnóstico usa esse).
        /// </summary>
        public static string ConfirmacaoDeEmail(string link)
        {
            var url = HtmlEncoder.Default.Encode(link);

            return $@"<!DOCTYPE html>
            <html lang=""pt-BR"">
            <head>
              <meta charset=""utf-8"">
              <meta name=""viewport"" content=""width=device-width, initial-scale=1"">
              <title>Confirme seu e-mail</title>
            </head>
            <body style=""margin:0; padding:0; background:{Papel};"">
              <div style=""display:none; max-height:0; overflow:hidden; opacity:0;"">Falta só um passo para liberar o seu acesso ao Restaurante Italiano.</div>

              <table role=""presentation"" width=""100%"" cellpadding=""0"" cellspacing=""0"" style=""background:{Papel}; padding:32px 12px;"">
                <tr>
                  <td align=""center"">
                    <table role=""presentation"" width=""560"" cellpadding=""0"" cellspacing=""0"" style=""width:100%; max-width:560px; background:{Cartao}; border:1px solid {Linha};"">

                      <tr>
                        <td style=""background:{Pomodoro}; height:6px; line-height:6px; font-size:0;"">&nbsp;</td>
                      </tr>

                      <tr>
                        <td align=""center"" style=""padding:32px 32px 8px;"">
                          <div style=""font-family:{FonteSerifa}; font-size:34px; line-height:40px; color:{Tinta};"">Restaurante Italiano</div>
                        </td>
                      </tr>

                      <tr>
                        <td style=""padding:8px 32px 0;"">
                          <div style=""border-top:1px dotted {Linha}; font-size:0; line-height:0;"">&nbsp;</div>
                        </td>
                      </tr>

                      <tr>
                        <td style=""padding:20px 32px 8px; font-family:{FonteTexto}; font-size:16px; line-height:24px; color:{TintaSuave};"">
                          <h1 style=""margin:0 0 12px; font-family:{FonteSerifa}; font-weight:400; font-size:28px; line-height:34px; color:{Tinta};"">Confirme o seu e-mail</h1>
                          <p style=""margin:0 0 12px;"">Bem-vindo(a)! Para liberar o seu acesso ao sistema, confirme que este e-mail é seu clicando no botão abaixo.</p>
                        </td>
                      </tr>

                      <tr>
                        <td align=""center"" style=""padding:12px 32px 24px;"">
                          <table role=""presentation"" cellpadding=""0"" cellspacing=""0"">
                            <tr>
                              <td align=""center"" bgcolor=""{Tinta}"" style=""background:{Tinta};"">
                                <a href=""{url}"" style=""display:inline-block; padding:14px 32px; font-family:{FonteTexto}; font-size:16px; font-weight:bold; color:#ffffff; text-decoration:none; border-bottom:3px solid {Pomodoro};"">Confirmar meu e-mail</a>
                              </td>
                            </tr>
                          </table>
                        </td>
                      </tr>

                      <tr>
                        <td style=""padding:0 32px 24px; font-family:{FonteTexto}; font-size:13px; line-height:20px; color:{TintaClara};"">
                          Se o botão não funcionar, copie e cole este endereço no navegador:<br>
                          <a href=""{url}"" style=""color:{Pomodoro}; word-break:break-all;"">{url}</a>
                        </td>
                      </tr>

                      <tr>
                        <td style=""padding:0 32px;"">
                          <div style=""border-top:1px dotted {Linha}; font-size:0; line-height:0;"">&nbsp;</div>
                        </td>
                      </tr>

                      <tr>
                        <td style=""padding:16px 32px 28px; font-family:{FonteTexto}; font-size:12px; line-height:18px; color:{TintaClara};"">
                          Você recebeu esta mensagem porque este e-mail foi usado para criar um acesso no Restaurante Italiano.
                          Se não foi você, é só ignorar: nada será ativado.
                        </td>
                      </tr>

                    </table>
                  </td>
                </tr>
              </table>
            </body>
            </html>";
        }
    }
}
