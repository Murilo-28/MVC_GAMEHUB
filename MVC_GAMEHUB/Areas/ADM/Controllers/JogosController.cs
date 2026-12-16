using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MVC_GAMEHUB.Filters;
using MVC_GAMEHUB.Models;

namespace MVC_GAMEHUB.Areas.ADM.Controllers
{
    [Area("ADM")]
    [SessaoAutorizada("ADM")]
    public class JogosController : Controller
    {
        private const string CamposEditaveis =
            "Nome,Categoria,Preco,ImagemUrl,Descricao,Desenvolvedora,AnoLancamento,TamanhoGb,RequisitosMinimos";

        private readonly Contexto _context;

        public JogosController(Contexto context)
        {
            _context = context;
        }

        public async Task<IActionResult> Loja()
        {
            var jogos = await _context.Jogos.ToListAsync();
            return View(jogos);
        }

        public IActionResult Create()
        {
            return View(new Jogo());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind(CamposEditaveis)] Jogo jogo)
        {
            Validar(jogo);

            if (!ModelState.IsValid)
                return View(jogo);

            _context.Jogos.Add(jogo);
            await _context.SaveChangesAsync();

            TempData["Sucesso"] = $"{jogo.Nome} foi cadastrado.";
            return RedirectToAction("Loja", "Jogos", new { area = "ADM" });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var jogo = await _context.Jogos.FindAsync(id);

            if (jogo == null)
                return NotFound();

            var nome = jogo.Nome;

            _context.TemposJogo.RemoveRange(_context.TemposJogo.Where(t => t.JogoId == id));
            _context.Jogos.Remove(jogo);
            await _context.SaveChangesAsync();

            TempData["Sucesso"] = $"{nome} foi excluído.";
            return RedirectToAction("Loja", "Jogos", new { area = "ADM" });
        }

        public async Task<IActionResult> Editar(int id)
        {
            var jogo = await _context.Jogos
                .Include(j => j.Conquistas)
                .FirstOrDefaultAsync(j => j.Id == id);

            if (jogo == null) return NotFound();
            return View(jogo);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Editar(int id, [Bind(CamposEditaveis)] Jogo jogo)
        {
            var jogoBanco = await _context.Jogos
                .Include(j => j.Conquistas)
                .FirstOrDefaultAsync(j => j.Id == id);

            if (jogoBanco == null) return NotFound();

            Validar(jogo);

            if (!ModelState.IsValid)
            {
                jogo.Id = id;
                jogo.Conquistas = jogoBanco.Conquistas;
                return View(jogo);
            }

            jogoBanco.Nome = jogo.Nome;
            jogoBanco.Categoria = jogo.Categoria;
            jogoBanco.Preco = jogo.Preco;
            jogoBanco.ImagemUrl = jogo.ImagemUrl;
            jogoBanco.Descricao = jogo.Descricao;
            jogoBanco.Desenvolvedora = jogo.Desenvolvedora;
            jogoBanco.AnoLancamento = jogo.AnoLancamento;
            jogoBanco.TamanhoGb = jogo.TamanhoGb;
            jogoBanco.RequisitosMinimos = jogo.RequisitosMinimos;

            await _context.SaveChangesAsync();

            TempData["Sucesso"] = $"{jogoBanco.Nome} foi atualizado.";
            return RedirectToAction("Loja", "Jogos", new { area = "ADM" });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AdicionarConquista(int jogoId, string? titulo, string? descricao, int pontos)
        {
            var existe = await _context.Jogos.AnyAsync(j => j.Id == jogoId);
            if (!existe) return NotFound();

            if (string.IsNullOrWhiteSpace(titulo))
            {
                TempData["Erro"] = "Informe o título da conquista.";
                return RedirectToAction(nameof(Editar), new { id = jogoId });
            }

            _context.Conquistas.Add(new Conquista
            {
                JogoId = jogoId,
                Titulo = titulo.Trim(),
                Descricao = string.IsNullOrWhiteSpace(descricao) ? null : descricao.Trim(),
                Pontos = Math.Clamp(pontos, 0, 1000)
            });
            await _context.SaveChangesAsync();

            TempData["Sucesso"] = "Conquista adicionada.";
            return RedirectToAction(nameof(Editar), new { id = jogoId });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RemoverConquista(int id)
        {
            var conquista = await _context.Conquistas.FindAsync(id);
            if (conquista == null) return NotFound();

            var jogoId = conquista.JogoId;

            _context.Conquistas.Remove(conquista);
            await _context.SaveChangesAsync();

            TempData["Sucesso"] = "Conquista removida.";
            return RedirectToAction(nameof(Editar), new { id = jogoId });
        }

        public async Task<IActionResult> Detalhes(int id)
        {
            var jogo = await _context.Jogos.FindAsync(id);
            if (jogo == null) return NotFound();
            return View(jogo);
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
            var itens = LerCarrinho();

            if (!itens.Any() || string.IsNullOrWhiteSpace(formaPagamento))
                return RedirectToAction("Carrinho");

            var usuarioNome = HttpContext.Session.GetString("UsuarioNome") ?? "";
            var usuarioId = int.Parse(HttpContext.Session.GetString("UsuarioId") ?? "0");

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

        public async Task<IActionResult> Usuarios()
        {
            var usuarios = await _context.Usuarios.ToListAsync();
            return View(usuarios);
        }

        private void Validar(Jogo jogo)
        {
            jogo.Nome = jogo.Nome?.Trim();
            jogo.ImagemUrl = jogo.ImagemUrl?.Trim();

            if (string.IsNullOrWhiteSpace(jogo.Nome))
                ModelState.AddModelError(nameof(Jogo.Nome), "Informe o nome do jogo.");

            if (string.IsNullOrWhiteSpace(jogo.Categoria) || !Categorias.Todas.Contains(jogo.Categoria))
                ModelState.AddModelError(nameof(Jogo.Categoria), "Escolha uma categoria da lista.");

            if (jogo.Preco < 0)
                ModelState.AddModelError(nameof(Jogo.Preco), "O preço não pode ser negativo.");

            if (!string.IsNullOrWhiteSpace(jogo.ImagemUrl))
            {
                var valido = Uri.TryCreate(jogo.ImagemUrl, UriKind.Absolute, out var uri)
                             && uri.Scheme == Uri.UriSchemeHttps;

                if (!valido)
                    ModelState.AddModelError(nameof(Jogo.ImagemUrl), "Use um link de imagem que comece com https://");
            }

            if (jogo.AnoLancamento.HasValue &&
                (jogo.AnoLancamento < 1970 || jogo.AnoLancamento > DateTime.Now.Year + 2))
            {
                ModelState.AddModelError(nameof(Jogo.AnoLancamento), "Informe um ano de lançamento válido.");
            }

            if (jogo.TamanhoGb.HasValue && jogo.TamanhoGb < 0)
                ModelState.AddModelError(nameof(Jogo.TamanhoGb), "O tamanho não pode ser negativo.");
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