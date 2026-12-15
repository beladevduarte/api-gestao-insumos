using ZCK.OrdensProducao.Api.Dtos;
using ZCK.OrdensProducao.Api.Models;
using ZCK.OrdensProducao.Api.Servicos;
using ZCK.OrdensProducao.Api.Tests.Fakes;

namespace ZCK.OrdensProducao.Api.Tests.Insumos
{
    public class InsumoServiceTests
    {
        private readonly FakeInsumoRepository _repositorio = new();
        private readonly InsumoService _servico;

        public InsumoServiceTests()
        {
            _servico = new InsumoService(_repositorio);
        }

        private static Insumo Novo(string nome, string unidade = "Kg", decimal custo = 1m) =>
            new() { Nome = nome, UnidadeMedida = unidade, Custo = custo };

        [Fact]
        public async Task Criar_grava_o_insumo_normalizado_e_devolve_o_id()
        {
            var resultado = await _servico.CriarAsync(new InsumoRequest("  Açúcar  ", "kg", 3.99m));

            Assert.True(resultado.Sucesso);
            Assert.Equal(new InsumoResponse(1, "Açúcar", "Kg", 3.99m), resultado.Valor);
            Assert.Single(_repositorio.Insumos);
            Assert.Equal(1, _repositorio.VezesSalvo);
        }

        [Fact]
        public async Task Criar_com_dados_invalidos_nao_grava()
        {
            var resultado = await _servico.CriarAsync(new InsumoRequest("", "Kg", 1m));

            Assert.Equal(TipoFalha.Validacao, resultado.Falha);
            Assert.Contains("nome", resultado.Erros.Keys);
            Assert.Empty(_repositorio.Insumos);
            Assert.Equal(0, _repositorio.VezesSalvo);
        }

        [Theory]
        [InlineData("Farinha")]
        [InlineData("FARINHA")]
        [InlineData("  farinha ")]
        public async Task Criar_com_nome_repetido_sem_diferenciar_caixa_e_conflito(string nome)
        {
            _repositorio.Com(Novo("Farinha"));

            var resultado = await _servico.CriarAsync(new InsumoRequest(nome, "Kg", 1m));

            Assert.Equal(TipoFalha.Conflito, resultado.Falha);
            Assert.Single(_repositorio.Insumos);
        }

        [Fact]
        public async Task Atualizar_altera_os_campos()
        {
            _repositorio.Com(Novo("Farinha"));

            var resultado = await _servico.AtualizarAsync(1, new InsumoRequest("Farinha integral", "g", 0.5m));

            Assert.True(resultado.Sucesso);
            Assert.Equal(new InsumoResponse(1, "Farinha integral", "g", 0.5m), resultado.Valor);
            Assert.Equal(1, _repositorio.VezesSalvo);
        }

        [Fact]
        public async Task Atualizar_mantendo_o_proprio_nome_nao_e_conflito()
        {
            _repositorio.Com(Novo("Farinha"));

            var resultado = await _servico.AtualizarAsync(1, new InsumoRequest("FARINHA", "Kg", 2m));

            Assert.True(resultado.Sucesso);
        }

        [Fact]
        public async Task Atualizar_com_nome_de_outro_insumo_e_conflito()
        {
            _repositorio.Com(Novo("Farinha"), Novo("Sal"));

            var resultado = await _servico.AtualizarAsync(2, new InsumoRequest("farinha", "Kg", 2m));

            Assert.Equal(TipoFalha.Conflito, resultado.Falha);
            Assert.Equal("Sal", _repositorio.Insumos[1].Nome);
        }

        [Fact]
        public async Task Atualizar_insumo_inexistente_e_nao_encontrado()
        {
            var resultado = await _servico.AtualizarAsync(99, new InsumoRequest("Farinha", "Kg", 2m));

            Assert.Equal(TipoFalha.NaoEncontrado, resultado.Falha);
        }

        [Fact]
        public async Task Atualizar_com_dados_invalidos_nao_altera()
        {
            _repositorio.Com(Novo("Farinha"));

            var resultado = await _servico.AtualizarAsync(1, new InsumoRequest("Farinha", "Kg", -1m));

            Assert.Equal(TipoFalha.Validacao, resultado.Falha);
            Assert.Equal(1m, _repositorio.Insumos[0].Custo);
        }

        [Fact]
        public async Task Excluir_remove_o_insumo()
        {
            _repositorio.Com(Novo("Farinha"));

            var resultado = await _servico.ExcluirAsync(1);

            Assert.True(resultado.Sucesso);
            Assert.Empty(_repositorio.Insumos);
        }

        [Fact]
        public async Task Excluir_insumo_inexistente_e_nao_encontrado()
        {
            var resultado = await _servico.ExcluirAsync(1);

            Assert.Equal(TipoFalha.NaoEncontrado, resultado.Falha);
        }

        [Fact]
        public async Task Obter_devolve_o_insumo_ou_nao_encontrado()
        {
            _repositorio.Com(Novo("Farinha"));

            Assert.Equal("Farinha", (await _servico.ObterAsync(1)).Valor!.Nome);
            Assert.Equal(TipoFalha.NaoEncontrado, (await _servico.ObterAsync(2)).Falha);
        }

        [Fact]
        public async Task Listar_devolve_dtos_ordenados_por_nome()
        {
            _repositorio.Com(Novo("Sal"), Novo("Açúcar"), Novo("Farinha"));

            var lista = await _servico.ListarAsync();

            Assert.Equal(new[] { "Açúcar", "Farinha", "Sal" }, lista.Select(i => i.Nome));
        }
    }
}
