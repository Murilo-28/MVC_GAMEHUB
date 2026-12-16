namespace MVC_GAMEHUB.Models
{
    public class BibliotecaItem
    {
        public int? JogoId { get; set; }
        public string Nome { get; set; } = "";
        public string? ImagemUrl { get; set; }
        public string? Categoria { get; set; }
        public DateTime DataCompra { get; set; }
        public int Minutos { get; set; }
        public int ConquistasObtidas { get; set; }
        public int ConquistasTotal { get; set; }
    }

    public class ConquistaStatus
    {
        public Conquista Conquista { get; set; } = null!;
        public bool Desbloqueada { get; set; }
        public DateTime? Data { get; set; }
    }

    public class JogoBibliotecaViewModel
    {
        public Jogo Jogo { get; set; } = null!;
        public DateTime DataCompra { get; set; }
        public decimal PrecoPago { get; set; }
        public int Minutos { get; set; }
        public DateTime? UltimaSessao { get; set; }
        public List<ConquistaStatus> Conquistas { get; set; } = new();
        public bool ModoTeste { get; set; }

        public int ConquistasObtidas => Conquistas.Count(c => c.Desbloqueada);
        public int PontosObtidos => Conquistas.Where(c => c.Desbloqueada).Sum(c => c.Conquista.Pontos);
        public int PontosTotal => Conquistas.Sum(c => c.Conquista.Pontos);
    }
}