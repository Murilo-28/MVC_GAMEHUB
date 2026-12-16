namespace MVC_GAMEHUB.Models
{
    public class Mensagem
    {
        public int Id { get; set; }

        public int RemetenteId { get; set; }

        public string RemetenteNome { get; set; } = "";

        public int? DestinatarioId { get; set; }

        public int? JogoId { get; set; }

        public string Texto { get; set; } = "";

        public DateTime Data { get; set; }
    }
}