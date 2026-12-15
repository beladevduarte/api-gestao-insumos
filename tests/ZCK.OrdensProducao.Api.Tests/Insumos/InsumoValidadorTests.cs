using ZCK.OrdensProducao.Api.Dtos;
using ZCK.OrdensProducao.Api.Servicos;

namespace ZCK.OrdensProducao.Api.Tests.Insumos
{
    public class InsumoValidadorTests
    {
        private static InsumoRequest Valido(string? nome = "Farinha", string? unidade = "Kg", decimal? custo = 4.50m) =>
            new(nome, unidade, custo);

        [Fact]
        public void Insumo_valido_nao_tem_erros()
        {
            var (insumo, erros) = InsumoValidador.Validar(Valido());

            Assert.Empty(erros);
            Assert.Equal(new InsumoNormalizado("Farinha", "Kg", 4.50m), insumo);
        }

        [Fact]
        public void Corpo_nulo_e_invalido()
        {
            var (insumo, erros) = InsumoValidador.Validar(null);

            Assert.Null(insumo);
            Assert.Contains("body", erros.Keys);
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("   ")]
        public void Nome_e_obrigatorio(string? nome)
        {
            var (_, erros) = InsumoValidador.Validar(Valido(nome: nome));

            Assert.Equal("O nome é obrigatório.", Assert.Single(erros["nome"]));
        }

        [Theory]
        [InlineData("A")]
        [InlineData("  A  ")]
        public void Nome_com_menos_de_2_caracteres_e_invalido(string nome)
        {
            var (_, erros) = InsumoValidador.Validar(Valido(nome: nome));

            Assert.Contains("entre 2 e 100", Assert.Single(erros["nome"]));
        }

        [Fact]
        public void Nome_com_101_caracteres_e_invalido()
        {
            var (_, erros) = InsumoValidador.Validar(Valido(nome: new string('a', 101)));

            Assert.True(erros.ContainsKey("nome"));
        }

        [Fact]
        public void Nome_com_exatamente_2_e_100_caracteres_e_valido()
        {
            Assert.Empty(InsumoValidador.Validar(Valido(nome: "Sal")).Erros);
            Assert.Empty(InsumoValidador.Validar(Valido(nome: "Ab")).Erros);
            Assert.Empty(InsumoValidador.Validar(Valido(nome: new string('a', 100))).Erros);
        }

        [Fact]
        public void Espacos_sobrando_no_nome_sao_removidos()
        {
            var (insumo, _) = InsumoValidador.Validar(Valido(nome: "  Farinha   de   trigo  "));

            Assert.Equal("Farinha de trigo", insumo!.Nome);
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        public void Unidade_e_obrigatoria(string? unidade)
        {
            var (_, erros) = InsumoValidador.Validar(Valido(unidade: unidade));

            Assert.Equal("A unidade de medida é obrigatória.", Assert.Single(erros["unidadeMedida"]));
        }

        [Theory]
        [InlineData("Litro")]
        [InlineData("cx")]
        [InlineData("kgs")]
        public void Unidade_fora_da_lista_e_invalida(string unidade)
        {
            var (_, erros) = InsumoValidador.Validar(Valido(unidade: unidade));

            Assert.StartsWith("Unidade de medida inválida", Assert.Single(erros["unidadeMedida"]));
        }

        [Theory]
        [InlineData("Kg", "Kg")]
        [InlineData("kg", "Kg")]
        [InlineData("G", "g")]
        [InlineData("l", "L")]
        [InlineData("ML", "mL")]
        [InlineData("un", "Un")]
        [InlineData(" m ", "m")]
        public void Unidade_aceita_qualquer_caixa_e_grava_a_grafia_oficial(string enviada, string gravada)
        {
            var (insumo, _) = InsumoValidador.Validar(Valido(unidade: enviada));

            Assert.Equal(gravada, insumo!.UnidadeMedida);
        }

        [Fact]
        public void Custo_e_obrigatorio()
        {
            var (_, erros) = InsumoValidador.Validar(Valido(custo: null));

            Assert.Equal("O custo é obrigatório.", Assert.Single(erros["custo"]));
        }

        [Theory]
        [InlineData("0")]
        [InlineData("-1")]
        [InlineData("-0.01")]
        public void Custo_deve_ser_maior_que_zero(string custo)
        {
            var (_, erros) = InsumoValidador.Validar(Valido(custo: decimal.Parse(custo, System.Globalization.CultureInfo.InvariantCulture)));

            Assert.Equal("O custo deve ser maior que zero.", Assert.Single(erros["custo"]));
        }

        [Theory]
        [InlineData("1.234")]
        [InlineData("0.001")]
        public void Custo_com_mais_de_2_casas_e_invalido(string custo)
        {
            var (_, erros) = InsumoValidador.Validar(Valido(custo: decimal.Parse(custo, System.Globalization.CultureInfo.InvariantCulture)));

            Assert.Equal("O custo deve ter no máximo 2 casas decimais.", Assert.Single(erros["custo"]));
        }

        [Theory]
        [InlineData("0.01")]
        [InlineData("1.5")]
        [InlineData("1.50")]
        [InlineData("999999999.99")]
        public void Custo_com_ate_2_casas_e_valido(string custo)
        {
            var (_, erros) = InsumoValidador.Validar(Valido(custo: decimal.Parse(custo, System.Globalization.CultureInfo.InvariantCulture)));

            Assert.Empty(erros);
        }

        [Fact]
        public void Custo_acima_do_maximo_e_invalido()
        {
            var (_, erros) = InsumoValidador.Validar(Valido(custo: 1_000_000_000m));

            Assert.True(erros.ContainsKey("custo"));
        }

        [Fact]
        public void Varios_campos_invalidos_retornam_todos_os_erros()
        {
            var (_, erros) = InsumoValidador.Validar(new InsumoRequest("", "xx", 0));

            Assert.Equal(new[] { "nome", "unidadeMedida", "custo" }, erros.Keys.ToArray());
        }
    }
}
