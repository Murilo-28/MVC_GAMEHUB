namespace MVC_GAMEHUB.Models
{
    public static class Pagamentos
    {
        public const decimal DescontoPix = 0.05m;
        public const decimal ParcelaMinima = 10m;
        public const int ParcelasMaximas = 6;

        public static readonly string[] Metodos = { "pix", "credito", "debito", "boleto" };

        public static bool MetodoValido(string? metodo)
        {
            return metodo != null && Metodos.Contains(metodo);
        }

        public static int MaxParcelas(decimal subtotal)
        {
            var maximo = (int)Math.Floor(subtotal / ParcelaMinima);
            return Math.Clamp(maximo, 1, ParcelasMaximas);
        }

        public static decimal CalcularTotal(decimal subtotal, string metodo)
        {
            if (metodo == "pix")
                return subtotal - Math.Round(subtotal * DescontoPix, 2, MidpointRounding.AwayFromZero);

            return subtotal;
        }

        public static string Descricao(string metodo, int parcelas)
        {
            return metodo switch
            {
                "pix" => "Pix",
                "credito" => parcelas > 1
                    ? $"Cartão de crédito ({parcelas}x sem juros)"
                    : "Cartão de crédito (à vista)",
                "debito" => "Cartão de débito",
                "boleto" => "Boleto bancário",
                _ => "Não informado"
            };
        }

        public static bool LuhnValido(string numero)
        {
            var soma = 0;
            var dobrar = false;

            for (var i = numero.Length - 1; i >= 0; i--)
            {
                var c = numero[i];
                if (c < '0' || c > '9') return false;

                var digito = c - '0';
                if (dobrar)
                {
                    digito *= 2;
                    if (digito > 9) digito -= 9;
                }

                soma += digito;
                dobrar = !dobrar;
            }

            return soma % 10 == 0;
        }

        public static bool ValidadeValida(string? validade)
        {
            if (string.IsNullOrWhiteSpace(validade)) return false;

            var partes = validade.Trim().Split('/');
            if (partes.Length != 2) return false;

            if (!int.TryParse(partes[0], out var mes) || !int.TryParse(partes[1], out var ano))
                return false;

            if (mes < 1 || mes > 12) return false;
            if (partes[1].Length == 2) ano += 2000;
            if (ano < 2000 || ano > 2100) return false;

            var ultimoDia = new DateTime(ano, mes, 1).AddMonths(1).AddDays(-1);
            return ultimoDia >= DateTime.Today;
        }
    }
}