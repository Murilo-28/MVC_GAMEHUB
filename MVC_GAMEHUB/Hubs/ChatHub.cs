using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using MVC_GAMEHUB.Models;

namespace MVC_GAMEHUB.Hubs
{
    public class ChatHub : Hub
    {
        private readonly Contexto _context;

        public ChatHub(Contexto context)
        {
            _context = context;
        }

        public override async Task OnConnectedAsync()
        {
            var http = Context.GetHttpContext();
            if (http == null)
            {
                Context.Abort();
                return;
            }

            await http.Session.LoadAsync();

            var idTexto = http.Session.GetString("UsuarioId");
            var nome = http.Session.GetString("UsuarioNome");
            var perfil = http.Session.GetString("UsuarioPerfil");

            if (!int.TryParse(idTexto, out var usuarioId) || usuarioId == 0
                || perfil != "USR" || string.IsNullOrEmpty(nome))
            {
                Context.Abort();
                return;
            }

            Context.Items["UsuarioId"] = usuarioId;
            Context.Items["UsuarioNome"] = nome;

            await Groups.AddToGroupAsync(Context.ConnectionId, GrupoUsuario(usuarioId));

            var jogos = await _context.PedidoItens
                .Where(i => i.Pedido.UsuarioId == usuarioId && i.JogoId != null)
                .Select(i => i.JogoId)
                .Distinct()
                .ToListAsync();

            foreach (var jogoId in jogos)
            {
                if (jogoId.HasValue)
                    await Groups.AddToGroupAsync(Context.ConnectionId, GrupoJogo(jogoId.Value));
            }

            await base.OnConnectedAsync();
        }

        public async Task EnviarParaAmigo(int amigoId, string texto)
        {
            var (id, nome) = UsuarioAtual();

            var limpo = Limpar(texto);
            if (limpo == null) return;

            var saoAmigos = await _context.Amizades.AnyAsync(a =>
                a.Status == "Aceita" &&
                ((a.SolicitanteId == id && a.DestinatarioId == amigoId) ||
                 (a.SolicitanteId == amigoId && a.DestinatarioId == id)));

            if (!saoAmigos)
                throw new HubException("Vocês ainda não são amigos.");

            var mensagem = new Mensagem
            {
                RemetenteId = id,
                RemetenteNome = nome,
                DestinatarioId = amigoId,
                Texto = limpo,
                Data = DateTime.Now
            };

            _context.Mensagens.Add(mensagem);
            await _context.SaveChangesAsync();

            await Clients
                .Groups(new[] { GrupoUsuario(id), GrupoUsuario(amigoId) })
                .SendAsync("ReceberMensagem", Montar(mensagem));
        }

        public async Task EnviarParaComunidade(int jogoId, string texto)
        {
            var (id, nome) = UsuarioAtual();

            var limpo = Limpar(texto);
            if (limpo == null) return;

            var possui = await _context.PedidoItens
                .AnyAsync(i => i.JogoId == jogoId && i.Pedido.UsuarioId == id);

            if (!possui)
                throw new HubException("Só quem comprou o jogo participa da comunidade.");

            var mensagem = new Mensagem
            {
                RemetenteId = id,
                RemetenteNome = nome,
                JogoId = jogoId,
                Texto = limpo,
                Data = DateTime.Now
            };

            _context.Mensagens.Add(mensagem);
            await _context.SaveChangesAsync();

            await Clients.Group(GrupoJogo(jogoId)).SendAsync("ReceberMensagem", Montar(mensagem));
        }

        private (int Id, string Nome) UsuarioAtual()
        {
            if (Context.Items.TryGetValue("UsuarioId", out var id) && id is int usuarioId
                && Context.Items.TryGetValue("UsuarioNome", out var nome) && nome is string usuarioNome)
            {
                return (usuarioId, usuarioNome);
            }

            throw new HubException("Sessão inválida. Entre novamente.");
        }

        private static string? Limpar(string? texto)
        {
            if (string.IsNullOrWhiteSpace(texto)) return null;

            texto = texto.Trim();
            return texto.Length > 500 ? texto.Substring(0, 500) : texto;
        }

        private static object Montar(Mensagem m)
        {
            return new
            {
                id = m.Id,
                remetenteId = m.RemetenteId,
                remetenteNome = m.RemetenteNome,
                destinatarioId = m.DestinatarioId,
                jogoId = m.JogoId,
                texto = m.Texto,
                data = m.Data
            };
        }

        private static string GrupoUsuario(int id) => $"usuario-{id}";

        private static string GrupoJogo(int id) => $"jogo-{id}";
    }
}