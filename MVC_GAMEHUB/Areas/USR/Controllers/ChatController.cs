using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MVC_GAMEHUB.Filters;
using MVC_GAMEHUB.Models;

namespace MVC_GAMEHUB.Areas.USR.Controllers
{
    [Area("USR")]
    [SessaoAutorizada("USR")]
    public class ChatController : Controller
    {
        private readonly Contexto _context;

        public ChatController(Contexto context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index()
        {
            var usuarioId = UsuarioIdLogado();

            var amizades = await _context.Amizades
                .AsNoTracking()
                .Where(a => a.SolicitanteId == usuarioId || a.DestinatarioId == usuarioId)
                .ToListAsync();

            var outrosIds = amizades
                .Select(a => a.SolicitanteId == usuarioId ? a.DestinatarioId : a.SolicitanteId)
                .Distinct()
                .ToList();

            var usuarios = await _context.Usuarios
                .AsNoTracking()
                .Where(u => outrosIds.Contains(u.Id))
                .Select(u => new { u.Id, u.Nome, u.Email })
                .ToDictionaryAsync(u => u.Id);

            var modelo = new ChatViewModel { UsuarioId = usuarioId };

            foreach (var a in amizades)
            {
                var outroId = a.SolicitanteId == usuarioId ? a.DestinatarioId : a.SolicitanteId;
                if (!usuarios.TryGetValue(outroId, out var outro)) continue;

                if (a.Status == "Aceita")
                {
                    modelo.Amigos.Add(new AmigoItem { AmizadeId = a.Id, Id = outro.Id, Nome = outro.Nome });
                }
                else
                {
                    var item = new PedidoAmizadeItem
                    {
                        AmizadeId = a.Id,
                        UsuarioId = outro.Id,
                        Nome = outro.Nome,
                        Email = outro.Email
                    };

                    if (a.DestinatarioId == usuarioId)
                        modelo.Recebidos.Add(item);
                    else
                        modelo.Enviados.Add(item);
                }
            }

            modelo.Amigos = modelo.Amigos.OrderBy(a => a.Nome).ToList();

            var jogosIds = await _context.PedidoItens
                .AsNoTracking()
                .Where(i => i.Pedido.UsuarioId == usuarioId && i.JogoId != null)
                .Select(i => i.JogoId)
                .Distinct()
                .ToListAsync();

            var ids = jogosIds.Where(i => i.HasValue).Select(i => i!.Value).ToList();

            modelo.Comunidades = await _context.Jogos
                .AsNoTracking()
                .Where(j => ids.Contains(j.Id))
                .OrderBy(j => j.Nome)
                .Select(j => new ComunidadeItem
                {
                    JogoId = j.Id,
                    Nome = j.Nome ?? "",
                    ImagemUrl = j.ImagemUrl
                })
                .ToListAsync();

            return View(modelo);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AdicionarAmigo(string? email)
        {
            var usuarioId = UsuarioIdLogado();
            var alvoEmail = (email ?? "").Trim();

            if (alvoEmail.Length == 0)
            {
                TempData["Erro"] = "Digite o e-mail do amigo.";
                return RedirectToAction(nameof(Index));
            }

            var alvo = await _context.Usuarios
                .FirstOrDefaultAsync(u => u.Email == alvoEmail && u.Perfil == "USR");

            if (alvo == null)
            {
                TempData["Erro"] = "Nenhum usuário encontrado com esse e-mail.";
                return RedirectToAction(nameof(Index));
            }

            if (alvo.Id == usuarioId)
            {
                TempData["Erro"] = "Você não pode adicionar a si mesmo.";
                return RedirectToAction(nameof(Index));
            }

            var existente = await _context.Amizades.FirstOrDefaultAsync(a =>
                (a.SolicitanteId == usuarioId && a.DestinatarioId == alvo.Id) ||
                (a.SolicitanteId == alvo.Id && a.DestinatarioId == usuarioId));

            if (existente != null)
            {
                if (existente.Status == "Aceita")
                {
                    TempData["Erro"] = $"Você e {alvo.Nome} já são amigos.";
                }
                else if (existente.SolicitanteId == usuarioId)
                {
                    TempData["Erro"] = "Você já enviou um pedido para essa pessoa.";
                }
                else
                {
                    existente.Status = "Aceita";
                    await _context.SaveChangesAsync();
                    TempData["Sucesso"] = $"{alvo.Nome} já tinha te enviado um pedido. Vocês agora são amigos!";
                }

                return RedirectToAction(nameof(Index));
            }

            _context.Amizades.Add(new Amizade
            {
                SolicitanteId = usuarioId,
                DestinatarioId = alvo.Id,
                Status = "Pendente",
                Data = DateTime.Now
            });
            await _context.SaveChangesAsync();

            TempData["Sucesso"] = $"Pedido enviado para {alvo.Nome}.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ResponderPedido(int id, bool aceitar)
        {
            var usuarioId = UsuarioIdLogado();

            var amizade = await _context.Amizades.FirstOrDefaultAsync(a =>
                a.Id == id && a.DestinatarioId == usuarioId && a.Status == "Pendente");

            if (amizade == null) return NotFound();

            if (aceitar)
            {
                amizade.Status = "Aceita";
                TempData["Sucesso"] = "Pedido aceito. Vocês já podem conversar.";
            }
            else
            {
                _context.Amizades.Remove(amizade);
                TempData["Sucesso"] = "Pedido recusado.";
            }

            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RemoverAmizade(int id)
        {
            var usuarioId = UsuarioIdLogado();

            var amizade = await _context.Amizades.FirstOrDefaultAsync(a =>
                a.Id == id && (a.SolicitanteId == usuarioId || a.DestinatarioId == usuarioId));

            if (amizade == null) return NotFound();

            _context.Amizades.Remove(amizade);
            await _context.SaveChangesAsync();

            TempData["Sucesso"] = "Amizade removida.";
            return RedirectToAction(nameof(Index));
        }

        public async Task<IActionResult> HistoricoAmigo(int amigoId)
        {
            var usuarioId = UsuarioIdLogado();

            var saoAmigos = await _context.Amizades.AnyAsync(a =>
                a.Status == "Aceita" &&
                ((a.SolicitanteId == usuarioId && a.DestinatarioId == amigoId) ||
                 (a.SolicitanteId == amigoId && a.DestinatarioId == usuarioId)));

            if (!saoAmigos) return StatusCode(403);

            var mensagens = await _context.Mensagens
                .AsNoTracking()
                .Where(m => m.JogoId == null &&
                    ((m.RemetenteId == usuarioId && m.DestinatarioId == amigoId) ||
                     (m.RemetenteId == amigoId && m.DestinatarioId == usuarioId)))
                .OrderByDescending(m => m.Data)
                .Take(50)
                .Select(m => new { m.Id, m.RemetenteId, m.RemetenteNome, m.DestinatarioId, m.JogoId, m.Texto, m.Data })
                .ToListAsync();

            mensagens.Reverse();
            return Json(mensagens);
        }

        public async Task<IActionResult> HistoricoComunidade(int jogoId)
        {
            var usuarioId = UsuarioIdLogado();

            var possui = await _context.PedidoItens
                .AnyAsync(i => i.JogoId == jogoId && i.Pedido.UsuarioId == usuarioId);

            if (!possui) return StatusCode(403);

            var mensagens = await _context.Mensagens
                .AsNoTracking()
                .Where(m => m.JogoId == jogoId)
                .OrderByDescending(m => m.Data)
                .Take(50)
                .Select(m => new { m.Id, m.RemetenteId, m.RemetenteNome, m.DestinatarioId, m.JogoId, m.Texto, m.Data })
                .ToListAsync();

            mensagens.Reverse();
            return Json(mensagens);
        }

        private int UsuarioIdLogado()
        {
            return int.Parse(HttpContext.Session.GetString("UsuarioId") ?? "0");
        }
    }
}