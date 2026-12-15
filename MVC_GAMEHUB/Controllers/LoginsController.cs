using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MVC_GAMEHUB.Models;
using System.Diagnostics;

namespace MVC_GAMEHUB.Controllers
{
    public class LoginsController : Controller
    {
        private readonly Contexto _context;
        private readonly PasswordHasher<Usuario> _hasher = new();

        public LoginsController(Contexto context)
        {
            _context = context;
        }

        public IActionResult TelaDeLogin()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> TelaDeLogin(LoginViewModel model)
        {
            if (!ModelState.IsValid)
                return View(model);

            var email = model.Email.Trim();

            var usuario = await _context.Usuarios
                .FirstOrDefaultAsync(u => u.Email == email);

            if (usuario == null)
            {
                ModelState.AddModelError(string.Empty, "Email ou senha inválidos.");
                return View(model);
            }

            var resultado = _hasher.VerifyHashedPassword(usuario, usuario.Senha, model.Senha);

            if (resultado == PasswordVerificationResult.Failed)
            {
                ModelState.AddModelError(string.Empty, "Email ou senha inválidos.");
                return View(model);
            }

            HttpContext.Session.SetString("UsuarioNome", usuario.Nome);
            HttpContext.Session.SetString("UsuarioPerfil", usuario.Perfil);
            HttpContext.Session.SetString("UsuarioId", usuario.Id.ToString());

            if (usuario.Perfil == "ADM")
                return RedirectToAction("Loja", "Jogos", new { area = "ADM" });

            return RedirectToAction("Loja", "Jogos", new { area = "USR" });
        }

        public IActionResult TelaDeCadastro()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> TelaDeCadastro([Bind("Nome,Telefone,Cpf,Email,Senha")] Usuario usuario)
        {
            ModelState.Remove(nameof(Usuario.Perfil));

            if (!ModelState.IsValid)
                return View(usuario);

            usuario.Email = usuario.Email.Trim();

            var existe = await _context.Usuarios.AnyAsync(u => u.Email == usuario.Email);

            if (existe)
            {
                ModelState.AddModelError(string.Empty, "Este email já está em uso.");
                return View(usuario);
            }

            usuario.Perfil = "USR";
            usuario.Senha = _hasher.HashPassword(usuario, usuario.Senha);

            _context.Add(usuario);
            await _context.SaveChangesAsync();

            return RedirectToAction("TelaDeLogin");
        }

        public IActionResult Logout()
        {
            HttpContext.Session.Clear();
            return RedirectToAction("TelaDeLogin");
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}