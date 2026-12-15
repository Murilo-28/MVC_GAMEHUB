using System.Globalization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MVC_GAMEHUB.Filters;
using MVC_GAMEHUB.Models;

namespace MVC_GAMEHUB.Areas.ADM.Controllers
{
    [Area("ADM")]
    [SessaoAutorizada("ADM")]
    public class ComprasController : Controller
    {
        private readonly Contexto _context;

        public ComprasController(Contexto context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index()
        {
            var pedidos = await _context.Pedidos
                .AsNoTracking()
                .Include(p => p.Itens)
                .OrderByDescending(p => p.DataPedido)
                .ToListAsync();

            var hoje = DateTime.Today;
            var ontem = hoje.AddDays(-1);

            var resumoHoje = Resumir(pedidos.Where(p => p.DataPedido.Date == hoje));
            var resumoOntem = Resumir(pedidos.Where(p => p.DataPedido.Date == ontem));

            var porMes = pedidos
                .GroupBy(p => new DateTime(p.DataPedido.Year, p.DataPedido.Month, 1))
                .ToDictionary(g => g.Key, g => Resumir(g));

            var cultura = CultureInfo.GetCultureInfo("pt-BR");

            var anos = pedidos
                .GroupBy(p => p.DataPedido.Year)
                .OrderByDescending(g => g.Key)
                .Select(ga => new AnoVendas
                {
                    Ano = ga.Key,
                    Resumo = Resumir(ga),
                    Meses = ga
                        .GroupBy(p => p.DataPedido.Month)
                        .OrderByDescending(gm => gm.Key)
                        .Select(gm =>
                        {
                            var inicio = new DateTime(ga.Key, gm.Key, 1);
                            var atual = porMes[inicio];
                            var anterior = porMes.TryGetValue(inicio.AddMonths(-1), out var a)
                                ? a
                                : new ResumoPeriodo();

                            var nome = cultura.DateTimeFormat.GetMonthName(gm.Key);
                            nome = char.ToUpper(nome[0]) + nome.Substring(1);

                            return new MesVendas
                            {
                                Ano = ga.Key,
                                Mes = gm.Key,
                                Nome = nome,
                                Resumo = atual,
                                Anterior = anterior,
                                VariacaoJogos = Variacao(atual.Jogos, anterior.Jogos),
                                VariacaoFaturamento = Variacao(atual.Faturamento, anterior.Faturamento),
                                Pedidos = gm.OrderByDescending(p => p.DataPedido).ToList()
                            };
                        })
                        .ToList()
                })
                .ToList();

            var modelo = new ComprasViewModel
            {
                Hoje = resumoHoje,
                Ontem = resumoOntem,
                VariacaoJogosDia = Variacao(resumoHoje.Jogos, resumoOntem.Jogos),
                VariacaoFaturamentoDia = Variacao(resumoHoje.Faturamento, resumoOntem.Faturamento),
                Total = Resumir(pedidos),
                Anos = anos
            };

            return View(modelo);
        }

        private static ResumoPeriodo Resumir(IEnumerable<Pedido> pedidos)
        {
            var lista = pedidos.ToList();

            return new ResumoPeriodo
            {
                Pedidos = lista.Count,
                Jogos = lista.Sum(p => p.Itens.Count),
                Faturamento = lista.Sum(p => p.Total)
            };
        }

        private static decimal? Variacao(decimal atual, decimal anterior)
        {
            if (anterior == 0) return null;
            return Math.Round((atual - anterior) / anterior * 100, 1);
        }
    }
}