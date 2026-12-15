namespace MVC_GAMEHUB.Models
{
    public class TempoJogo
    {
        public int Id { get; set; }

        public int UsuarioId { get; set; }

        public int JogoId { get; set; }

        public int Minutos { get; set; }

        public DateTime? UltimaSessao { get; set; }
    }
}