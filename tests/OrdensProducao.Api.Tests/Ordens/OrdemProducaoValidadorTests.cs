using OrdensProducao.Api.Dtos;
using OrdensProducao.Api.Servicos;

namespace OrdensProducao.Api.Tests.Ordens
{
    public class OrdemProducaoValidadorTests
    {
        private static ItemReceitaRequest Item(string? nome = "Farinha", decimal? quantidade = 1m) => new(nome, quantidade);

        [Fact]
        public void Ordem_valida_sem_itens_nao_tem_erros()
        {
            Assert.Empty(OrdemProducaoValidador.Validar(new CriarOrdemRequest("Pão", null)));
        }

        [Fact]
        public void Ordem_valida_com_itens_nao_tem_erros()
        {
            var erros = OrdemProducaoValidador.Validar(new CriarOrdemRequest("Pão", new() { Item(), Item("Sal", 0.0125m) }));

            Assert.Empty(erros);
        }

        [Fact]
        public void Corpo_nulo_e_invalido()
        {
            Assert.Contains("body", OrdemProducaoValidador.Validar(null).Keys);
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("   ")]
        public void Descricao_e_obrigatoria(string? descricao)
        {
            var erros = OrdemProducaoValidador.Validar(new CriarOrdemRequest(descricao, null));

            Assert.Equal("A descrição é obrigatória.", Assert.Single(erros["descricao"]));
        }

        [Fact]
        public void Descricao_acima_de_200_caracteres_e_invalida()
        {
            var erros = OrdemProducaoValidador.Validar(new CriarOrdemRequest(new string('a', 201), null));

            Assert.Contains("200", Assert.Single(erros["descricao"]));
        }

        [Fact]
        public void Item_nulo_e_invalido()
        {
            var erros = OrdemProducaoValidador.Validar(new CriarOrdemRequest("Pão", new() { null! }));

            Assert.Contains("itens[0]", erros.Keys);
        }

        [Theory]
        [InlineData(null)]
        [InlineData(" ")]
        public void Item_sem_nome_do_insumo_e_invalido(string? nome)
        {
            var erros = OrdemProducaoValidador.Validar(new CriarOrdemRequest("Pão", new() { Item(nome: nome) }));

            Assert.Equal("O nome do insumo é obrigatório.", Assert.Single(erros["itens[0].nomeInsumo"]));
        }

        [Theory]
        [InlineData(null)]
        [InlineData("0")]
        [InlineData("-2")]
        public void Quantidade_deve_ser_maior_que_zero(string? quantidade)
        {
            var valor = quantidade is null ? (decimal?)null : decimal.Parse(quantidade);
            var erros = OrdemProducaoValidador.Validar(new CriarOrdemRequest("Pão", new() { Item(quantidade: valor) }));

            Assert.Equal("A quantidade deve ser maior que zero.", Assert.Single(erros["itens[0].quantidade"]));
        }

        [Fact]
        public void Quantidade_com_mais_de_4_casas_e_invalida()
        {
            var erros = OrdemProducaoValidador.Validar(new CriarOrdemRequest("Pão", new() { Item(quantidade: 0.12345m) }));

            Assert.Equal("A quantidade deve ter no máximo 4 casas decimais.", Assert.Single(erros["itens[0].quantidade"]));
        }

        // Acima do que cabe na coluna decimal(18,4), o SQL Server recusava com erro 500.
        [Fact]
        public void Quantidade_acima_do_maximo_e_invalida()
        {
            var erros = OrdemProducaoValidador.Validar(new CriarOrdemRequest("Pão", new() { Item(quantidade: 1_000_000_000m) }));

            Assert.Equal("A quantidade deve ser no máximo 999.999.999,9999.", Assert.Single(erros["itens[0].quantidade"]));
        }

        [Fact]
        public void Quantidade_no_maximo_e_valida()
        {
            Assert.Empty(OrdemProducaoValidador.Validar(new CriarOrdemRequest("Pão", new() { Item(quantidade: 999_999_999.9999m) })));
        }

        [Theory]
        [InlineData(100, true)]
        [InlineData(101, false)]
        public void Nome_do_insumo_tem_o_mesmo_limite_do_cadastro(int tamanho, bool valido)
        {
            var item = new ItemReceitaRequest(new string('a', tamanho), 1m);

            var erros = OrdemProducaoValidador.Validar(new CriarOrdemRequest("Pão", new() { item }));

            Assert.Equal(valido, !erros.ContainsKey("itens[0].nomeInsumo"));
        }

        [Fact]
        public void Erro_aponta_o_indice_do_item_certo()
        {
            var erros = OrdemProducaoValidador.Validar(new CriarOrdemRequest("Pão", new() { Item(), Item(quantidade: -1m) }));

            Assert.Equal(new[] { "itens[1].quantidade" }, erros.Keys.ToArray());
        }
    }
}
