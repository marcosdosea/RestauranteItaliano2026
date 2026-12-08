namespace Core.DTO
{
    /// <summary>
    /// Um item consumido no atendimento, somando a quantidade de todos os pedidos
    /// que não foram cancelados
    /// </summary>
    public class ItemContaDto
    {
        public string Nome { get; set; } = string.Empty;

        public decimal Quantidade { get; set; }

        public decimal PrecoUnitario { get; set; }

        public decimal Total => Quantidade * PrecoUnitario;
    }
}
