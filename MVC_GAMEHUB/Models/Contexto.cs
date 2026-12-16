using Microsoft.EntityFrameworkCore;

namespace MVC_GAMEHUB.Models
{
    public class Contexto : DbContext
    {
        public Contexto(DbContextOptions<Contexto> options) : base(options)
        {
        }

        public DbSet<Usuario> Usuarios { get; set; }
        public DbSet<Jogo> Jogos { get; set; }
        public DbSet<Pedido> Pedidos { get; set; }
        public DbSet<PedidoItem> PedidoItens { get; set; }
        public DbSet<Conquista> Conquistas { get; set; }
        public DbSet<UsuarioConquista> UsuarioConquistas { get; set; }
        public DbSet<TempoJogo> TemposJogo { get; set; }
        public DbSet<Amizade> Amizades { get; set; }
        public DbSet<Mensagem> Mensagens { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<Jogo>().Property(j => j.Preco).HasColumnType("decimal(18,2)");
            modelBuilder.Entity<Jogo>().Property(j => j.TamanhoGb).HasColumnType("decimal(6,2)");
            modelBuilder.Entity<Pedido>().Property(p => p.Total).HasColumnType("decimal(18,2)");
            modelBuilder.Entity<PedidoItem>().Property(i => i.Preco).HasColumnType("decimal(18,2)");

            modelBuilder.Entity<TempoJogo>()
                .HasIndex(t => new { t.UsuarioId, t.JogoId })
                .IsUnique();

            modelBuilder.Entity<UsuarioConquista>()
                .HasIndex(u => new { u.UsuarioId, u.ConquistaId })
                .IsUnique();

            modelBuilder.Entity<Amizade>().Property(a => a.Status).HasMaxLength(20);
            modelBuilder.Entity<Amizade>().HasIndex(a => new { a.SolicitanteId, a.DestinatarioId });

            modelBuilder.Entity<Mensagem>().Property(m => m.Texto).HasMaxLength(500);
            modelBuilder.Entity<Mensagem>().Property(m => m.RemetenteNome).HasMaxLength(120);
            modelBuilder.Entity<Mensagem>().HasIndex(m => new { m.JogoId, m.Data });
            modelBuilder.Entity<Mensagem>().HasIndex(m => new { m.RemetenteId, m.DestinatarioId, m.Data });
        }
    }
}