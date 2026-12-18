using System.Globalization;
using System.Text;

namespace MVC_GAMEHUB.Models
{
    public static class PixPayload
    {
        public static string Gerar(string chave, string nome, string cidade, decimal valor)
        {
            var conta = Campo("00", "br.gov.bcb.pix") + Campo("01", chave.Trim());

            var payload =
                Campo("00", "01") +
                Campo("01", "11") +
                Campo("26", conta) +
                Campo("52", "0000") +
                Campo("53", "986") +
                (valor > 0 ? Campo("54", valor.ToString("0.00", CultureInfo.InvariantCulture)) : "") +
                Campo("58", "BR") +
                Campo("59", Texto(nome, 25, "LOJA")) +
                Campo("60", Texto(cidade, 15, "BRASIL")) +
                Campo("62", Campo("05", "***")) +
                "6304";

            return payload + Crc16(payload);
        }

        private static string Campo(string id, string valor)
        {
            return id + valor.Length.ToString("00") + valor;
        }

        private static string Texto(string texto, int maximo, string padrao)
        {
            var normalizado = texto.Normalize(NormalizationForm.FormD);
            var limpo = new StringBuilder();

            foreach (var c in normalizado)
            {
                if (CharUnicodeInfo.GetUnicodeCategory(c) == UnicodeCategory.NonSpacingMark)
                    continue;

                if (c < 128 && (char.IsLetterOrDigit(c) || c == ' '))
                    limpo.Append(char.ToUpperInvariant(c));
            }

            var resultado = limpo.ToString().Trim();

            if (resultado.Length > maximo)
                resultado = resultado.Substring(0, maximo).Trim();

            return resultado.Length == 0 ? padrao : resultado;
        }

        private static string Crc16(string texto)
        {
            ushort crc = 0xFFFF;

            foreach (var b in Encoding.ASCII.GetBytes(texto))
            {
                crc ^= (ushort)(b << 8);

                for (var i = 0; i < 8; i++)
                {
                    crc = (crc & 0x8000) != 0
                        ? (ushort)((crc << 1) ^ 0x1021)
                        : (ushort)(crc << 1);
                }
            }

            return crc.ToString("X4");
        }
    }
}