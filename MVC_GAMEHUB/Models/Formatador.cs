namespace MVC_GAMEHUB.Models
{
    public static class Formatador
    {
        public static string Tempo(int minutos)
        {
            if (minutos <= 0) return "0 min";

            var horas = minutos / 60;
            var resto = minutos % 60;

            if (horas == 0) return $"{resto} min";
            if (resto == 0) return $"{horas} h";
            return $"{horas} h {resto} min";
        }
    }
}