namespace MVC_GAMEHUB.Models
{
    public class Conquista
    {
        public int Id { get; set; }

        public int JogoId { get; set; }

        public Jogo Jogo { get; set; } = null!;

        public string Titulo { get; set; } = "";

        public string? Descricao { get; set; }

        public int Pontos { get; set; } = 10;
    }
}