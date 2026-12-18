using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MVC_GAMEHUB.Filters;
using MVC_GAMEHUB.Models;
using QRCoder;

namespace MVC_GAMEHUB.Areas.USR.Controllers
{
    [Area("USR")]
    [SessaoAutorizada("USR")]
    public class CheckoutController : Controller
    {
        private readonly Contexto _context;
        private readonly IConfiguration _config;

        public CheckoutController(Contexto context, IConfiguration config)
        {
            _context = context;
            _config = config;
        }

        public async Task<IActionResult> Pagamento()
        {
            var itens = await ItensAtualizados();

            if (!itens.Any())
            {
                TempData["Aviso"] = "Seu carrinho está vazio.";
                return RedirectToAction("Carrinho", "Jogos");
            }

            return View(Montar(itens, new PagamentoRequest()));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Finalizar(PagamentoRequest dados)
        {
            var itens = await ItensAtualizados();

            if (!itens.Any())
            {
                TempData["Aviso"] = "Seu carrinho está vazio.";
                return RedirectToAction("Carrinho", "Jogos");
            }

            var subtotal = itens.Sum(i => i.Preco);
            Validar(dados, subtotal);

            if (!ModelState.IsValid)
            {
                // Dados sensíveis nunca voltam para a tela.
                dados.NumeroCartao = null;
                dados.Cvv = null;
                return View("Pagamento", Montar(itens, dados));
            }

            var metodo = dados.Metodo!;
            var total = Pagamentos.CalcularTotal(subtotal, metodo);

            var pedido = new Pedido
            {
                UsuarioId = UsuarioIdLogado(),
                UsuarioNome = HttpContext.Session.GetString("UsuarioNome") ?? "",
                FormaPagamento = Pagamentos.Descricao(metodo, dados.Parcelas),
                Total = total,
                DataPedido = DateTime.Now,
                Itens = itens.Select(i => new PedidoItem
                {
                    JogoId = i.JogoId,
                    JogoNome = i.Nome,
                    JogoImagemUrl = string.IsNullOrWhiteSpace(i.ImagemUrl) ? null : i.ImagemUrl,
                    Preco = i.Preco
                }).ToList()
            };

            _context.Pedidos.Add(pedido);
            await _context.SaveChangesAsync();

            HttpContext.Session.Remove("Carrinho");
            TempData["CompraNova"] = true;

            return RedirectToAction(nameof(Confirmacao), new { id = pedido.Id });
        }

        public async Task<IActionResult> Confirmacao(int id)
        {
            var usuarioId = UsuarioIdLogado();

            var pedido = await _context.Pedidos
                .AsNoTracking()
                .Include(p => p.Itens)
                .FirstOrDefaultAsync(p => p.Id == id && p.UsuarioId == usuarioId);

            if (pedido == null) return NotFound();

            ViewBag.Nova = TempData["CompraNova"] != null;
            return View(pedido);
        }

        private PagamentoViewModel Montar(List<CarrinhoItem> itens, PagamentoRequest dados)
        {
            var modelo = new PagamentoViewModel { Itens = itens, Dados = dados };

            var chave = _config["Pix:Chave"];
            var nome = _config["Pix:Nome"];
            var cidade = _config["Pix:Cidade"];

            if (!string.IsNullOrWhiteSpace(chave) &&
                !string.IsNullOrWhiteSpace(nome) &&
                !string.IsNullOrWhiteSpace(cidade))
            {
                // Por padrão o valor é livre (a pessoa digita no app do banco).
                // Para fixar o valor do pedido, use "Pix": { "ValorFixo": true }.
                var valorFixo = _config.GetValue<bool>("Pix:ValorFixo");
                var valor = valorFixo ? modelo.TotalPix : 0m;

                var copiaECola = PixPayload.Gerar(chave, nome, cidade, valor);

                modelo.PixConfigurado = true;
                modelo.PixValorLivre = !valorFixo;
                modelo.PixCopiaECola = copiaECola;
                modelo.PixQrBase64 = GerarQrBase64(copiaECola);
                modelo.PixBeneficiario = nome.Trim();
            }

            return modelo;
        }

        private static string GerarQrBase64(string conteudo)
        {
            var gerador = new QRCodeGenerator();
            var dados = gerador.CreateQrCode(conteudo, QRCodeGenerator.ECCLevel.M);
            var png = new PngByteQRCode(dados).GetGraphic(10);
            return Convert.ToBase64String(png);
        }

        private void Validar(PagamentoRequest dados, decimal subtotal)
        {
            if (!Pagamentos.MetodoValido(dados.Metodo))
            {
                ModelState.AddModelError("Metodo", "Escolha uma forma de pagamento.");
                return;
            }

            if (dados.Metodo == "credito" || dados.Metodo == "debito")
            {
                var numero = new string((dados.NumeroCartao ?? "").Where(char.IsDigit).ToArray());
                if (numero.Length < 13 || numero.Length > 19 || !Pagamentos.LuhnValido(numero))
                    ModelState.AddModelError("NumeroCartao", "Número de cartão inválido.");

                if (string.IsNullOrWhiteSpace(dados.NomeCartao) || dados.NomeCartao.Trim().Length < 3)
                    ModelState.AddModelError("NomeCartao", "Informe o nome impresso no cartão.");

                if (!Pagamentos.ValidadeValida(dados.Validade))
                    ModelState.AddModelError("Validade", "Validade inválida ou cartão vencido (use MM/AA).");

                var cvv = new string((dados.Cvv ?? "").Where(char.IsDigit).ToArray());
                if (cvv.Length < 3 || cvv.Length > 4)
                    ModelState.AddModelError("Cvv", "CVV inválido.");

                if (dados.Metodo == "credito")
                {
                    var maximo = Pagamentos.MaxParcelas(subtotal);
                    if (dados.Parcelas < 1 || dados.Parcelas > maximo)
                        ModelState.AddModelError("Parcelas", "Quantidade de parcelas inválida.");
                }
                else
                {
                    dados.Parcelas = 1;
                }
            }
            else
            {
                dados.Parcelas = 1;
            }
        }

        private async Task<List<CarrinhoItem>> ItensAtualizados()
        {
            var usuarioId = UsuarioIdLogado();
            var carrinho = LerCarrinho();

            if (carrinho.Count == 0) return carrinho;

            var ids = carrinho.Select(c => c.JogoId).Distinct().ToList();

            var jogos = await _context.Jogos
                .AsNoTracking()
                .Where(j => ids.Contains(j.Id))
                .ToDictionaryAsync(j => j.Id);

            var compradosIds = await _context.PedidoItens
                .AsNoTracking()
                .Where(i => i.Pedido.UsuarioId == usuarioId && i.JogoId != null)
                .Select(i => i.JogoId)
                .Distinct()
                .ToListAsync();

            var comprados = compradosIds
                .Where(i => i.HasValue)
                .Select(i => i!.Value)
                .ToHashSet();

            var atualizados = new List<CarrinhoItem>();

            foreach (var item in carrinho)
            {
                if (comprados.Contains(item.JogoId)) continue;
                if (!jogos.TryGetValue(item.JogoId, out var jogo)) continue;

                atualizados.Add(new CarrinhoItem
                {
                    JogoId = jogo.Id,
                    Nome = jogo.Nome ?? "",
                    ImagemUrl = jogo.ImagemUrl ?? "",
                    Preco = jogo.Preco
                });
            }

            if (atualizados.Count != carrinho.Count)
                TempData["Aviso"] = "Alguns itens saíram do carrinho (jogo indisponível ou já comprado).";

            SalvarCarrinho(atualizados);
            return atualizados;
        }

        private int UsuarioIdLogado()
        {
            return int.Parse(HttpContext.Session.GetString("UsuarioId") ?? "0");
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