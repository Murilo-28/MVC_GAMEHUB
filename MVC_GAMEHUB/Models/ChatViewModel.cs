namespace MVC_GAMEHUB.Models
{
    public class AmigoItem
    {
        public int AmizadeId { get; set; }
        public int Id { get; set; }
        public string Nome { get; set; } = "";
    }

    public class PedidoAmizadeItem
    {
        public int AmizadeId { get; set; }
        public int UsuarioId { get; set; }
        public string Nome { get; set; } = "";
        public string Email { get; set; } = "";
    }

    public class ComunidadeItem
    {
        public int JogoId { get; set; }
        public string Nome { get; set; } = "";
        public string? ImagemUrl { get; set; }
    }

    public class ChatViewModel
    {
        public int UsuarioId { get; set; }
        public List<AmigoItem> Amigos { get; set; } = new();
        public List<PedidoAmizadeItem> Recebidos { get; set; } = new();
        public List<PedidoAmizadeItem> Enviados { get; set; } = new();
        public List<ComunidadeItem> Comunidades { get; set; } = new();
    }
}