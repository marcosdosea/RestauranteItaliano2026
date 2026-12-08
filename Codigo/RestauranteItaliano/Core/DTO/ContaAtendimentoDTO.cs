namespace Core.DTO
{
    /// <summary>
    /// Conta de um atendimento: o que foi consumido, os totais e quanto ainda falta pagar
    /// </summary>
    public class ContaAtendimentoDTO
    {
        public uint IdAtendimento { get; set; }

        public uint IdRestaurante { get; set; }

        public string Mesa { get; set; } = string.Empty;

        public string Restaurante { get; set; } = string.Empty;

        public DateTime Inicio { get; set; }

        /// <summary>
        /// I - INICIADO, C - CANCELADO, F - FINALIZADO
        /// </summary>
        public string Status { get; set; } = string.Empty;

        public IEnumerable<ItemContaDTO> Itens { get; set; } = new List<ItemContaDTO>();

        /// <summary>Soma dos itens consumidos</summary>
        public decimal Subtotal { get; set; }

        /// <summary>Taxa de serviço (10% do subtotal)</summary>
        public decimal TaxaServico { get; set; }

        public decimal Desconto { get; set; }

        /// <summary>Subtotal mais a taxa de serviço, menos o desconto</summary>
        public decimal Total { get; set; }

        public decimal TotalPago { get; set; }

        /// <summary>Quanto ainda falta pagar</summary>
        public decimal Saldo => Math.Max(Total - TotalPago, 0m);

        public bool EmAndamento => Status == "I";

        public bool Quitada => Total > 0m && Saldo == 0m;
    }
}
