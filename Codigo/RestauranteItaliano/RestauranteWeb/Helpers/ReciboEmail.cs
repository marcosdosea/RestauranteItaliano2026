using System.Globalization;
using System.Net;
using System.Text;
using Core.DTO;

namespace RestauranteWeb.Helpers
{
    /// <summary>
    /// Monta o recibo do pagamento enviado por e-mail ao cliente (nova funcionalidade do CS11).
    /// O e-mail usa tabelas e estilos na própria tag porque os programas de e-mail
    /// não leem folhas de estilo externas.
    /// </summary>
    public static class ReciboEmail
    {
        private static readonly CultureInfo CulturaBrasil = CultureInfo.GetCultureInfo("pt-BR");

        /// <summary>Assunto do e-mail do recibo</summary>
        public static string Assunto(ContaAtendimentoDto conta)
        {
            ArgumentNullException.ThrowIfNull(conta);
            return $"Recibo do pagamento · {conta.Restaurante} · {conta.Mesa}";
        }

        /// <summary>
        /// Corpo do recibo em HTML: os itens da conta, os totais, o pagamento feito agora
        /// e quanto ainda falta pagar. Os textos vindos do banco são codificados.
        /// </summary>
        public static string Corpo(ContaAtendimentoDto conta, string formaPagamento, decimal valorPago, DateTime dataHora)
        {
            ArgumentNullException.ThrowIfNull(conta);

            var html = new StringBuilder();
            html.Append("<div style=\"max-width:520px;margin:0 auto;padding:24px;background:#fffcf7;border:1px solid #1c1a17;font-family:Georgia,'Times New Roman',serif;color:#1c1a17\">");
            html.Append("<p style=\"margin:0;font-family:Arial,sans-serif;font-size:12px;letter-spacing:2px;text-transform:uppercase;color:#6a6357\">Recibo de pagamento</p>");
            html.Append("<h1 style=\"margin:8px 0 4px;font-size:30px;font-weight:normal\">").Append(Texto(conta.Restaurante)).Append("</h1>");
            html.Append("<p style=\"margin:0 0 18px;font-style:italic;color:#4a443c\">")
                .Append(Texto(conta.Mesa)).Append(" · ")
                .Append(Texto(dataHora.ToString("dd/MM/yyyy 'às' HH:mm", CulturaBrasil)))
                .Append("</p>");

            html.Append("<table role=\"presentation\" style=\"width:100%;border-collapse:collapse;border-top:4px double #1c1a17;font-size:16px\">");
            foreach (var item in conta.Itens)
            {
                Linha(html, $"{item.Quantidade.ToString("0.##", CulturaBrasil)} × {item.Nome}", item.Total, false);
            }
            Linha(html, "Subtotal", conta.Subtotal, false);
            Linha(html, "Serviço (10%)", conta.TaxaServico, false);
            if (conta.Desconto > 0m)
            {
                Linha(html, "Desconto", -conta.Desconto, false);
            }
            Linha(html, "Total da conta", conta.Total, true);
            html.Append("</table>");

            html.Append("<p style=\"margin:20px 0 0;padding:14px 16px;background:#eef2e6;border:1px solid #3e5b3f;color:#2c4430;font-size:17px\">")
                .Append("Pago agora em ").Append(Texto(formaPagamento)).Append(": <strong>")
                .Append(Moeda(valorPago)).Append("</strong></p>");

            var saldo = conta.Saldo;
            html.Append("<p style=\"margin:12px 0 0;font-size:16px\">")
                .Append(saldo > 0m ? "Ainda falta pagar: <strong>" + Moeda(saldo) + "</strong>" : "<strong>Conta quitada.</strong> Grazie e torni presto!")
                .Append("</p>");
            html.Append("</div>");

            return html.ToString();
        }

        private static void Linha(StringBuilder html, string descricao, decimal valor, bool destaque)
        {
            var estilo = destaque
                ? "padding:12px 0 0;border-top:1px solid #1c1a17;font-size:19px;font-weight:bold"
                : "padding:8px 0;border-bottom:1px dotted #bfb2a0";
            html.Append("<tr><td style=\"").Append(estilo).Append("\">").Append(Texto(descricao))
                .Append("</td><td style=\"").Append(estilo).Append(";text-align:right;white-space:nowrap\">")
                .Append(Moeda(valor)).Append("</td></tr>");
        }

        private static string Moeda(decimal valor) => Texto(valor.ToString("C", CulturaBrasil));

        private static string Texto(string? texto) => WebUtility.HtmlEncode(texto ?? string.Empty);
    }
}
