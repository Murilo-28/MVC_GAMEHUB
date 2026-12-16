namespace MVC_GAMEHUB.Models
{
    public class JogoLojaItem
    {
        public Jogo Jogo { get; set; } = null!;
        public int Compras { get; set; }
        public bool Comprado { get; set; }
        public bool NoCarrinho { get; set; }
    }

    public class LojaViewModel
    {
        public List<JogoLojaItem> Jogos { get; set; } = new();
        public List<string> ListaCategorias { get; set; } = new();
        public string Busca { get; set; } = "";
        public string Categoria { get; set; } = "";
        public string Ordem { get; set; } = "nome";
        public bool OcultarComprados { get; set; }
        public int TotalJogos { get; set; }
    }
}