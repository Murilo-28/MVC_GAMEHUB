namespace MVC_GAMEHUB.Models
{
    public class JogoDetalhesViewModel
    {
        public Jogo Jogo { get; set; } = null!;
        public int Compras { get; set; }
        public bool Comprado { get; set; }
        public bool NoCarrinho { get; set; }
        public List<Conquista> Conquistas { get; set; } = new();
        public List<Jogo> Relacionados { get; set; } = new();
    }
}