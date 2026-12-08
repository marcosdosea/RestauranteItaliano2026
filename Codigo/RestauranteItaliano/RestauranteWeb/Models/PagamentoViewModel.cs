using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace RestauranteWeb.Models
{
    /// <summary>
    /// Um pagamento do atendimento: usado no formulário de pagamento e na lista
    /// de pagamentos já feitos (CS11)
    /// </summary>
    public class PagamentoViewModel
    {
        [Display(Name = "Código")]
        public uint? Id { get; set; }

        [Required(ErrorMessage = "Informe o atendimento.")]
        public uint? IdAtendimento { get; set; }

        [Display(Name = "Forma de pagamento")]
        [Required(ErrorMessage = "Selecione a forma de pagamento.")]
        public uint? IdFormaPagamento { get; set; }

        [Display(Name = "Forma de pagamento")]
        [BindNever]
        [ValidateNever]
        public string? NomeFormaPagamento { get; set; }

        [Display(Name = "Valor")]
        [Required(ErrorMessage = "Informe o valor do pagamento.")]
        [Range(0.01, 99999999.99, ErrorMessage = "O {0} deve ser maior que zero.")]
        [DisplayFormat(DataFormatString = "{0:C}", ApplyFormatInEditMode = false)]
        public decimal? Valor { get; set; }

        [Display(Name = "Hora")]
        [BindNever]
        [ValidateNever]
        public DateTime? DataHora { get; set; }

        [Display(Name = "E-mail para o recibo")]
        [EmailAddress(ErrorMessage = "Informe um e-mail válido, como nome@exemplo.com.")]
        [StringLength(100, ErrorMessage = "O {0} deve ter no máximo {1} caracteres.")]
        public string? EmailRecibo { get; set; }
    }
}
