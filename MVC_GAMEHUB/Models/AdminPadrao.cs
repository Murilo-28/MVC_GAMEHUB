using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace MVC_GAMEHUB.Models
{
    public static class AdminPadrao
    {
        public static async Task GarantirAsync(Contexto db, IConfiguration config)
        {
            var email = config["AdminPadrao:Email"]?.Trim();
            if (string.IsNullOrWhiteSpace(email)) return;

            var existente = await db.Usuarios.FirstOrDefaultAsync(u => u.Email == email);

            if (existente != null)
            {
                if (existente.Perfil != "ADM")
                {
                    existente.Perfil = "ADM";
                    await db.SaveChangesAsync();
                }
                return;
            }

            var senha = config["AdminPadrao:Senha"];
            if (string.IsNullOrWhiteSpace(senha)) return;

            var admin = new Usuario
            {
                Nome = config["AdminPadrao:Nome"] ?? "Administrador",
                Email = email,
                Telefone = "00000000000",
                Cpf = "00000000000",
                Perfil = "ADM"
            };
            admin.Senha = new PasswordHasher<Usuario>().HashPassword(admin, senha);

            db.Usuarios.Add(admin);
            await db.SaveChangesAsync();
        }
    }
}