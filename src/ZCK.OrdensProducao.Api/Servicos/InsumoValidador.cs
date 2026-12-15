using System.Text.RegularExpressions;
using ZCK.OrdensProducao.Api.Dtos;

namespace ZCK.OrdensProducao.Api.Servicos
{
    public record InsumoNormalizado(string Nome, string UnidadeMedida, decimal Custo);

    // Regras de formato do insumo. Não acessa banco: a unicidade do nome fica no InsumoService.
    public static class InsumoValidador
    {
        public const int NomeMinimo = 2;
        public const int NomeMaximo = 100;
        public const decimal CustoMaximo = 999_999_999.99m;

        public static readonly IReadOnlyList<string> Unidades = new[] { "Kg", "g", "L", "mL", "Un", "m" };

        public static string NormalizarNome(string nome) =>
            Regex.Replace(nome.Trim(), @"\s+", " ");

        // Devolve o insumo normalizado ou os erros por campo (chaves iguais às do JSON).
        public static (InsumoNormalizado? Insumo, Dictionary<string, string[]> Erros) Validar(InsumoRequest? request)
        {
            var erros = new Dictionary<string, string[]>();

            if (request is null)
            {
                erros["body"] = new[] { "O corpo da requisição é obrigatório." };
                return (null, erros);
            }

            string nome = string.Empty;
            if (string.IsNullOrWhiteSpace(request.Nome))
            {
                erros["nome"] = new[] { "O nome é obrigatório." };
            }
            else
            {
                nome = NormalizarNome(request.Nome);
                if (nome.Length < NomeMinimo || nome.Length > NomeMaximo)
                    erros["nome"] = new[] { $"O nome deve ter entre {NomeMinimo} e {NomeMaximo} caracteres." };
            }

            string unidade = string.Empty;
            if (string.IsNullOrWhiteSpace(request.UnidadeMedida))
            {
                erros["unidadeMedida"] = new[] { "A unidade de medida é obrigatória." };
            }
            else
            {
                // Aceita "kg" ou "KG", mas grava sempre a grafia oficial ("Kg").
                var encontrada = Unidades.FirstOrDefault(u =>
                    string.Equals(u, request.UnidadeMedida.Trim(), StringComparison.OrdinalIgnoreCase));

                if (encontrada is null)
                    erros["unidadeMedida"] = new[] { $"Unidade de medida inválida. Use: {string.Join(", ", Unidades)}." };
                else
                    unidade = encontrada;
            }

            decimal custo = 0;
            if (request.Custo is null)
            {
                erros["custo"] = new[] { "O custo é obrigatório." };
            }
            else
            {
                custo = request.Custo.Value;
                if (custo <= 0)
                    erros["custo"] = new[] { "O custo deve ser maior que zero." };
                else if (custo > CustoMaximo)
                    erros["custo"] = new[] { "O custo deve ser no máximo 999.999.999,99." };
                else if (decimal.Round(custo, 2) != custo)
                    erros["custo"] = new[] { "O custo deve ter no máximo 2 casas decimais." };
            }

            if (erros.Count > 0)
                return (null, erros);

            return (new InsumoNormalizado(nome, unidade, custo), erros);
        }
    }
}
