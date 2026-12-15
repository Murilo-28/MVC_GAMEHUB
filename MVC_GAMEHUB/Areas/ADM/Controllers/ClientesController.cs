using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MVC_GAMEHUB.Filters;
using MVC_GAMEHUB.Models;

namespace MVC_GAMEHUB.Areas.ADM.Controllers
{
    [Area("ADM")]
    [SessaoAutorizada("ADM")]
    public class ClientesController : Controller
    {
        private readonly Contexto _context;

        public ClientesController(Contexto context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index()
        {
            var usuarios = await _context.Usuarios
                .AsNoTracking()
                .OrderBy(u => u.Nome)
                .ToListAsync();

            return View(usuarios);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AlterarPerfil(int id, string perfil)
        {
            if (perfil != "ADM" && perfil != "USR")
                return BadRequest();

            var usuario = await _context.Usuarios.FindAsync(id);
            if (usuario == null) return NotFound();

            var idLogado = int.Parse(HttpContext.Session.GetString("UsuarioId") ?? "0");

            if (perfil == "USR" && usuario.Perfil == "ADM")
            {
                if (usuario.Id == idLogado)
                {
                    TempData["Erro"] = "Você não pode remover o seu próprio acesso de administrador.";
                    return RedirectToAction(nameof(Index));
                }

                var totalAdm = await _context.Usuarios.CountAsync(u => u.Perfil == "ADM");
                if (totalAdm <= 1)
                {
                    TempData["Erro"] = "Precisa existir pelo menos um administrador.";
                    return RedirectToAction(nameof(Index));
                }
            }

            usuario.Perfil = perfil;
            await _context.SaveChangesAsync();

            TempData["Sucesso"] = perfil == "ADM"
                ? $"{usuario.Nome} agora é administrador. Ele precisa sair e entrar de novo para o acesso valer."
                : $"{usuario.Nome} voltou a ser usuário comum.";

            return RedirectToAction(nameof(Index));
        }
    }
}