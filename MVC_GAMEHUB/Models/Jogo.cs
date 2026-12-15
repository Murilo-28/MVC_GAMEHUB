using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace MVC_GAMEHUB.Models
{
    [Table("Jogos")]
    public class Jogo
    {
        [Column("Id")]
        public int Id { get; set; }

        [Column("Nome")]
        [Display(Name = "Nome")]
        public string? Nome { get; set; }

        [Column("Categoria")]
        [Display(Name = "Categoria")]
        public string? Categoria { get; set; }

        [Column("Preco")]
        [Display(Name = "Preço")]
        public decimal Preco { get; set; }

        [Column("ImagemUrl")]
        [Display(Name = "Link da imagem")]
        public string? ImagemUrl { get; set; }

        [Display(Name = "Descrição")]
        public string? Descricao { get; set; }

        [Display(Name = "Desenvolvedora")]
        public string? Desenvolvedora { get; set; }

        [Display(Name = "Ano de lançamento")]
        public int? AnoLancamento { get; set; }

        [Display(Name = "Tamanho (GB)")]
        public decimal? TamanhoGb { get; set; }

        [Display(Name = "Requisitos mínimos")]
        public string? RequisitosMinimos { get; set; }

        public List<Conquista> Conquistas { get; set; } = new();
    }
}