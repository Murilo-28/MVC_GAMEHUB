namespace MVC_GAMEHUB.Models
{
    public class UsuarioConquista
    {
        public int Id { get; set; }

        public int UsuarioId { get; set; }

        public int ConquistaId { get; set; }

        public Conquista Conquista { get; set; } = null!;

        public DateTime DataDesbloqueio { get; set; }
    }
}