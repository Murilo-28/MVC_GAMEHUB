using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MVC_GAMEHUB.Filters;
using MVC_GAMEHUB.Models;

namespace MVC_GAMEHUB.Areas.USR.Controllers
{
    [Area("USR")]
    [SessaoAutorizada("USR")]
    public class JogosController : Controller
    {
        private readonly Contexto _context;

        public JogosController(Contexto context)
        {
            _context = context;
        }

        public async Task<IActionResult> Loja(string? busca, string? categoria, string? ordem, bool ocultarComprados = false)
        {
            var usuarioId = UsuarioIdLogado();

            var jogos = await _context.Jogos.AsNoTracking().ToListAsync();

            var comprasPorJogo = await _context.PedidoItens
                .Where(i => i.JogoId != null)
                .GroupBy(i => i.JogoId)
                .Select(g => new { JogoId = g.Key, Total = g.Count() })
                .ToListAsync();
            var compras = comprasPorJogo.ToDictionary(x => x.JogoId!.Value, x => x.Total);

            var comprados = await IdsComprados(usuarioId);
            var noCarrinho = LerCarrinho().Select(c => c.JogoId).ToHashSet();

            IEnumerable<JogoLojaItem> itens = jogos.Select(j => new JogoLojaItem
            {
                Jogo = j,
                Compras = compras.GetValueOrDefault(j.Id),
                Comprado = comprados.Contains(j.Id),
                NoCarrinho = noCarrinho.Contains(j.Id)
            });

            var texto = (busca ?? "").Trim();
            if (texto.Length > 0)
                itens = itens.Where(i => (i.Jogo.Nome ?? "").Contains(texto, StringComparison.OrdinalIgnoreCase));

            if (!string.IsNullOrEmpty(categoria))
                itens = itens.Where(i => i.Jogo.Categoria == categoria);

            if (ocultarComprados)
                itens = itens.Where(i => !i.Comprado);

            var ordemAtual = ordem ?? "nome";
            itens = ordemAtual switch
            {
                "nome-desc" => itens.OrderByDescending(i => i.Jogo.Nome),
                "preco-asc" => itens.OrderBy(i => i.Jogo.Preco),
                "preco-desc" => itens.OrderByDescending(i => i.Jogo.Preco),
                "populares" => itens.OrderByDescending(i => i.Compras).ThenBy(i => i.Jogo.Nome),
                "recentes" => itens.OrderByDescending(i => i.Jogo.Id),
                _ => itens.OrderBy(i => i.Jogo.Nome)
            };

            var modelo = new LojaViewModel
            {
                Jogos = itens.ToList(),
                ListaCategorias = jogos
                    .Select(j => j.Categoria ?? "")
                    .Where(c => c != "")
                    .Distinct()
                    .OrderBy(c => c)
                    .ToList(),
                Busca = texto,
                Categoria = categoria ?? "",
                Ordem = ordemAtual,
                OcultarComprados = ocultarComprados,
                TotalJogos = jogos.Count
            };

            return View(modelo);
        }

        public async Task<IActionResult> Detalhes(int id)
        {
            var jogo = await _context.Jogos.FindAsync(id);
            if (jogo == null) return NotFound();
            return View(jogo);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AdicionarRapido(int id, string? retorno)
        {
            var jogo = await _context.Jogos.FindAsync(id);
            if (jogo == null) return NotFound();

            var comprados = await IdsComprados(UsuarioIdLogado());

            if (comprados.Contains(id))
            {
                TempData["Aviso"] = "Você já tem este jogo na sua biblioteca.";
            }
            else
            {
                var itens = LerCarrinho();

                if (itens.Any(i => i.JogoId == id))
                {
                    TempData["Aviso"] = "Este jogo já está no carrinho.";
                }
                else
                {
                    itens.Add(new CarrinhoItem
                    {
                        JogoId = jogo.Id,
                        Nome = jogo.Nome ?? "",
                        ImagemUrl = jogo.ImagemUrl ?? "",
                        Preco = jogo.Preco
                    });
                    SalvarCarrinho(itens);
                    TempData["Sucesso"] = $"{jogo.Nome} foi adicionado ao carrinho.";
                }
            }

            if (!string.IsNullOrEmpty(retorno) && Url.IsLocalUrl(retorno))
                return LocalRedirect(retorno);

            return RedirectToAction(nameof(Loja));
        }

        public IActionResult AdicionarCarrinho(int id)
        {
            var jogo = _context.Jogos.Find(id);
            if (jogo == null) return NotFound();

            var itens = LerCarrinho();

            if (!itens.Any(i => i.JogoId == id))
            {
                itens.Add(new CarrinhoItem
                {
                    JogoId = jogo.Id,
                    Nome = jogo.Nome ?? "",
                    ImagemUrl = jogo.ImagemUrl ?? "",
                    Preco = jogo.Preco
                });
            }

            SalvarCarrinho(itens);
            return RedirectToAction("Carrinho");
        }

        public IActionResult Carrinho()
        {
            return View(LerCarrinho());
        }

        public IActionResult RemoverCarrinho(int id)
        {
            var itens = LerCarrinho();
            itens.RemoveAll(i => i.JogoId == id);
            SalvarCarrinho(itens);
            return RedirectToAction("Carrinho");
        }

        [HttpPost]
        public async Task<IActionResult> FinalizarCompra(string formaPagamento)
        {
            var usuarioId = UsuarioIdLogado();
            var comprados = await IdsComprados(usuarioId);

            var itens = LerCarrinho()
                .Where(i => !comprados.Contains(i.JogoId))
                .ToList();

            if (!itens.Any() || string.IsNullOrWhiteSpace(formaPagamento))
            {
                SalvarCarrinho(itens);
                return RedirectToAction("Carrinho");
            }

            var usuarioNome = HttpContext.Session.GetString("UsuarioNome") ?? "";

            var pedido = new Pedido
            {
                UsuarioId = usuarioId,
                UsuarioNome = usuarioNome,
                FormaPagamento = formaPagamento,
                Total = itens.Sum(i => i.Preco),
                DataPedido = DateTime.Now,
                Itens = itens.Select(i => new PedidoItem
                {
                    JogoId = i.JogoId,
                    JogoNome = i.Nome,
                    JogoImagemUrl = i.ImagemUrl,
                    Preco = i.Preco
                }).ToList()
            };

            _context.Pedidos.Add(pedido);
            await _context.SaveChangesAsync();

            HttpContext.Session.Remove("Carrinho");
            return View(pedido);
        }

        private int UsuarioIdLogado()
        {
            return int.Parse(HttpContext.Session.GetString("UsuarioId") ?? "0");
        }

        private async Task<HashSet<int>> IdsComprados(int usuarioId)
        {
            var ids = await _context.PedidoItens
                .Where(i => i.Pedido.UsuarioId == usuarioId && i.JogoId != null)
                .Select(i => i.JogoId)
                .Distinct()
                .ToListAsync();

            return ids.Where(i => i.HasValue).Select(i => i!.Value).ToHashSet();
        }

        private List<CarrinhoItem> LerCarrinho()
        {
            var carrinho = HttpContext.Session.GetString("Carrinho");
            return carrinho != null
                ? System.Text.Json.JsonSerializer.Deserialize<List<CarrinhoItem>>(carrinho) ?? new List<CarrinhoItem>()
                : new List<CarrinhoItem>();
        }

        private void SalvarCarrinho(List<CarrinhoItem> itens)
        {
            HttpContext.Session.SetString("Carrinho",
                System.Text.Json.JsonSerializer.Serialize(itens));
        }
    }
}