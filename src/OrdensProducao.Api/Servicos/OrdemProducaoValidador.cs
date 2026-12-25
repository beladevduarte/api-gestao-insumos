using OrdensProducao.Api.Dtos;

namespace OrdensProducao.Api.Servicos
{
    public static class OrdemProducaoValidador
    {
        public const int DescricaoMaxima = 200;
        // Cabe com folga na coluna decimal(18,4).
        public static readonly decimal QuantidadeMaxima = 999_999_999.9999m;

        public static Dictionary<string, string[]> Validar(CriarOrdemRequest? request)
        {
            var erros = new Dictionary<string, string[]>();

            if (request is null)
            {
                erros["body"] = new[] { "O corpo da requisição é obrigatório." };
                return erros;
            }

            if (string.IsNullOrWhiteSpace(request.Descricao))
                erros["descricao"] = new[] { "A descrição é obrigatória." };
            else if (request.Descricao.Trim().Length > DescricaoMaxima)
                erros["descricao"] = new[] { $"A descrição deve ter no máximo {DescricaoMaxima} caracteres." };

            var itens = request.Itens ?? new List<ItemReceitaRequest>();
            for (var i = 0; i < itens.Count; i++)
            {
                var item = itens[i];
                if (item is null)
                {
                    erros[$"itens[{i}]"] = new[] { "Item inválido." };
                    continue;
                }

                if (string.IsNullOrWhiteSpace(item.NomeInsumo))
                    erros[$"itens[{i}].nomeInsumo"] = new[] { "O nome do insumo é obrigatório." };
                else if (item.NomeInsumo.Trim().Length > InsumoValidador.NomeMaximo)
                    erros[$"itens[{i}].nomeInsumo"] = new[] { $"O nome do insumo deve ter no máximo {InsumoValidador.NomeMaximo} caracteres." };

                if (item.Quantidade is null or <= 0)
                    erros[$"itens[{i}].quantidade"] = new[] { "A quantidade deve ser maior que zero." };
                else if (item.Quantidade > QuantidadeMaxima)
                    erros[$"itens[{i}].quantidade"] = new[] { "A quantidade deve ser no máximo 999.999.999,9999." };
                else if (decimal.Round(item.Quantidade.Value, 4) != item.Quantidade.Value)
                    erros[$"itens[{i}].quantidade"] = new[] { "A quantidade deve ter no máximo 4 casas decimais." };
            }

            return erros;
        }
    }
}
