namespace MVC_GAMEHUB.Models
{
    public class Amizade
    {
        public int Id { get; set; }

        public int SolicitanteId { get; set; }

        public int DestinatarioId { get; set; }

        public string Status { get; set; } = "Pendente";

        public DateTime Data { get; set; }
    }
}