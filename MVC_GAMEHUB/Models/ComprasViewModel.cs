namespace MVC_GAMEHUB.Models
{
    public class ResumoPeriodo
    {
        public int Pedidos { get; set; }
        public int Jogos { get; set; }
        public decimal Faturamento { get; set; }
    }

    public class MesVendas
    {
        public int Ano { get; set; }
        public int Mes { get; set; }
        public string Nome { get; set; } = "";
        public ResumoPeriodo Resumo { get; set; } = new();
        public ResumoPeriodo Anterior { get; set; } = new();
        public decimal? VariacaoJogos { get; set; }
        public decimal? VariacaoFaturamento { get; set; }
        public List<Pedido> Pedidos { get; set; } = new();
    }

    public class AnoVendas
    {
        public int Ano { get; set; }
        public ResumoPeriodo Resumo { get; set; } = new();
        public List<MesVendas> Meses { get; set; } = new();
    }

    public class ComprasViewModel
    {
        public ResumoPeriodo Hoje { get; set; } = new();
        public ResumoPeriodo Ontem { get; set; } = new();
        public decimal? VariacaoJogosDia { get; set; }
        public decimal? VariacaoFaturamentoDia { get; set; }
        public ResumoPeriodo Total { get; set; } = new();
        public List<AnoVendas> Anos { get; set; } = new();
    }
}