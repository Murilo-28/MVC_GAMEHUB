using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace MVC_GAMEHUB.Filters
{
    public class SessaoAutorizadaAttribute : ActionFilterAttribute
    {
        private readonly string _perfil;

        public SessaoAutorizadaAttribute(string perfil)
        {
            _perfil = perfil;
        }

        public override void OnActionExecuting(ActionExecutingContext context)
        {
            var session = context.HttpContext.Session;
            var id = session.GetString("UsuarioId");
            var perfil = session.GetString("UsuarioPerfil");

            if (string.IsNullOrEmpty(id) || perfil != _perfil)
            {
                context.Result = new RedirectToActionResult("TelaDeLogin", "Logins", new { area = "" });
            }
        }
    }
}