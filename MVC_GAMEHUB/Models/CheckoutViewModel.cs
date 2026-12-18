namespace MVC_GAMEHUB.Models
{
    public class PagamentoRequest
    {
        public string? Metodo { get; set; }
        public string? NumeroCartao { get; set; }
        public string? NomeCartao { get; set; }
        public string? Validade { get; set; }
        public string? Cvv { get; set; }
        public int Parcelas { get; set; } = 1;
    }

    public class PagamentoViewModel
    {
        public List<CarrinhoItem> Itens { get; set; } = new();
        public PagamentoRequest Dados { get; set; } = new();

        public bool PixConfigurado { get; set; }
        public bool PixValorLivre { get; set; }
        public string? PixCopiaECola { get; set; }
        public string? PixQrBase64 { get; set; }
        public string? PixBeneficiario { get; set; }

        public decimal Subtotal => Itens.Sum(i => i.Preco);
        public decimal TotalPix => Pagamentos.CalcularTotal(Subtotal, "pix");
        public decimal DescontoPix => Subtotal - TotalPix;
        public int MaxParcelas => Pagamentos.MaxParcelas(Subtotal);
    }
}