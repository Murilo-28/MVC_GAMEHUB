using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MVC_GAMEHUB.Filters;
using MVC_GAMEHUB.Models;

namespace MVC_GAMEHUB.Areas.USR.Controllers
{
    [Area("USR")]
    [SessaoAutorizada("USR")]
    public class BibliotecaController : Controller
    {
        private readonly Contexto _context;
        private readonly IWebHostEnvironment _env;

        public BibliotecaController(Contexto context, IWebHostEnvironment env)
        {
            _context = context;
            _env = env;
        }

        public async Task<IActionResult> Biblioteca()
        {
            var usuarioId = UsuarioIdLogado();

            var compras = await _context.PedidoItens
                .AsNoTracking()
                .Where(i => i.Pedido.UsuarioId == usuarioId)
                .Select(i => new { i.JogoId, i.JogoNome, i.JogoImagemUrl, Data = i.Pedido.DataPedido })
                .ToListAsync();

            var ids = compras
                .Where(c => c.JogoId.HasValue)
                .Select(c => c.JogoId!.Value)
                .Distinct()
                .ToList();

            var jogos = await _context.Jogos
                .AsNoTracking()
                .Where(j => ids.Contains(j.Id))
                .ToDictionaryAsync(j => j.Id);

            var tempos = await _context.TemposJogo
                .AsNoTracking()
                .Where(t => t.UsuarioId == usuarioId)
                .ToDictionaryAsync(t => t.JogoId);

            var totais = (await _context.Conquistas
                    .AsNoTracking()
                    .Where(c => ids.Contains(c.JogoId))
                    .Select(c => c.JogoId)
                    .ToListAsync())
                .GroupBy(x => x)
                .ToDictionary(g => g.Key, g => g.Count());

            var obtidas = (await _context.UsuarioConquistas
                    .AsNoTracking()
                    .Where(u => u.UsuarioId == usuarioId)
                    .Select(u => u.Conquista.JogoId)
                    .ToListAsync())
                .GroupBy(x => x)
                .ToDictionary(g => g.Key, g => g.Count());

            var lista = new List<BibliotecaItem>();

            foreach (var grupo in compras.GroupBy(c => c.JogoId.HasValue ? "id:" + c.JogoId : "nome:" + c.JogoNome))
            {
                var primeiro = grupo.OrderBy(c => c.Data).First();

                Jogo? jogo = null;
                if (primeiro.JogoId.HasValue)
                    jogos.TryGetValue(primeiro.JogoId.Value, out jogo);

                var jogoId = jogo?.Id;
                var minutos = 0;
                var total = 0;
                var obtida = 0;

                if (jogoId.HasValue)
                {
                    if (tempos.TryGetValue(jogoId.Value, out var tempo))
                        minutos = tempo.Minutos;

                    total = totais.GetValueOrDefault(jogoId.Value);
                    obtida = obtidas.GetValueOrDefault(jogoId.Value);
                }

                lista.Add(new BibliotecaItem
                {
                    JogoId = jogoId,
                    Nome = jogo?.Nome ?? primeiro.JogoNome,
                    ImagemUrl = jogo?.ImagemUrl ?? primeiro.JogoImagemUrl,
                    Categoria = jogo?.Categoria,
                    DataCompra = primeiro.Data,
                    Minutos = minutos,
                    ConquistasTotal = total,
                    ConquistasObtidas = obtida
                });
            }

            return View(lista.OrderBy(i => i.Nome).ToList());
        }

        public async Task<IActionResult> Detalhes(int id)
        {
            var usuarioId = UsuarioIdLogado();

            var compra = await _context.PedidoItens
                .AsNoTracking()
                .Where(i => i.JogoId == id && i.Pedido.UsuarioId == usuarioId)
                .OrderBy(i => i.Pedido.DataPedido)
                .Select(i => new { i.Preco, Data = i.Pedido.DataPedido })
                .FirstOrDefaultAsync();

            if (compra == null)
            {
                TempData["Aviso"] = "Este jogo não está na sua biblioteca.";
                return RedirectToAction(nameof(Biblioteca));
            }

            var jogo = await _context.Jogos
                .AsNoTracking()
                .Include(j => j.Conquistas)
                .FirstOrDefaultAsync(j => j.Id == id);

            if (jogo == null) return NotFound();

            var tempo = await _context.TemposJogo
                .AsNoTracking()
                .FirstOrDefaultAsync(t => t.UsuarioId == usuarioId && t.JogoId == id);

            var desbloqueios = await _context.UsuarioConquistas
                .AsNoTracking()
                .Where(u => u.UsuarioId == usuarioId && u.Conquista.JogoId == id)
                .ToDictionaryAsync(u => u.ConquistaId, u => u.DataDesbloqueio);

            var conquistas = new List<ConquistaStatus>();

            foreach (var c in jogo.Conquistas.OrderBy(x => x.Id))
            {
                DateTime? data = null;
                if (desbloqueios.TryGetValue(c.Id, out var d))
                    data = d;

                conquistas.Add(new ConquistaStatus
                {
                    Conquista = c,
                    Desbloqueada = data.HasValue,
                    Data = data
                });
            }

            var modelo = new JogoBibliotecaViewModel
            {
                Jogo = jogo,
                DataCompra = compra.Data,
                PrecoPago = compra.Preco,
                Minutos = tempo?.Minutos ?? 0,
                UltimaSessao = tempo?.UltimaSessao,
                Conquistas = conquistas,
                ModoTeste = _env.IsDevelopment()
            };

            return View(modelo);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RegistrarSessao(int jogoId, int minutos = 1)
        {
            var usuarioId = UsuarioIdLogado();

            var possui = await _context.PedidoItens
                .AnyAsync(i => i.JogoId == jogoId && i.Pedido.UsuarioId == usuarioId);

            if (!possui) return StatusCode(403);

            minutos = Math.Clamp(minutos, 1, 5);

            var tempo = await _context.TemposJogo
                .FirstOrDefaultAsync(t => t.UsuarioId == usuarioId && t.JogoId == jogoId);

            if (tempo == null)
            {
                tempo = new TempoJogo { UsuarioId = usuarioId, JogoId = jogoId };
                _context.TemposJogo.Add(tempo);
            }

            tempo.Minutos += minutos;
            tempo.UltimaSessao = DateTime.Now;

            await _context.SaveChangesAsync();

            return Json(new { minutos = tempo.Minutos, texto = Formatador.Tempo(tempo.Minutos) });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DesbloquearTeste(int conquistaId)
        {
            if (!_env.IsDevelopment()) return NotFound();

            var usuarioId = UsuarioIdLogado();

            var conquista = await _context.Conquistas.FindAsync(conquistaId);
            if (conquista == null) return NotFound();

            var possui = await _context.PedidoItens
                .AnyAsync(i => i.JogoId == conquista.JogoId && i.Pedido.UsuarioId == usuarioId);

            if (!possui) return NotFound();

            var jaTem = await _context.UsuarioConquistas
                .AnyAsync(u => u.UsuarioId == usuarioId && u.ConquistaId == conquistaId);

            if (!jaTem)
            {
                _context.UsuarioConquistas.Add(new UsuarioConquista
                {
                    UsuarioId = usuarioId,
                    ConquistaId = conquistaId,
                    DataDesbloqueio = DateTime.Now
                });
                await _context.SaveChangesAsync();
            }

            return RedirectToAction(nameof(Detalhes), null, new { id = conquista.JogoId }, "conquistas");
        }

        private int UsuarioIdLogado()
        {
            return int.Parse(HttpContext.Session.GetString("UsuarioId") ?? "0");
        }
    }
}