using OrdensProducao.Api.Dtos;
using OrdensProducao.Api.Models;
using OrdensProducao.Api.Repositorios;
using OrdensProducao.Api.Servicos;
using OrdensProducao.Api.Tests.Fakes;

namespace OrdensProducao.Api.Tests.Ordens
{
    public class OrdemProducaoServiceTests
    {
        private readonly FakeOrdemProducaoRepository _repositorio = new();
        private readonly OrdemProducaoService _servico;

        public OrdemProducaoServiceTests()
        {
            _servico = new OrdemProducaoService(_repositorio);
        }

        private OrdemProducao Semear(string status = StatusOrdem.Pendente)
        {
            var ordem = new OrdemProducao { Descricao = "Pão", Status = status };
            _repositorio.Adicionar(ordem);
            return ordem;
        }

        [Fact]
        public async Task Criar_grava_pendente_e_sem_espacos_sobrando()
        {
            var resultado = await _servico.CriarAsync(
                new CriarOrdemRequest("  Pão ", new() { new ItemReceitaRequest(" Sal ", 2m) }));

            Assert.True(resultado.Sucesso);
            var ordem = Assert.Single(_repositorio.Ordens);
            Assert.Equal(("Pão", StatusOrdem.Pendente), (ordem.Descricao, ordem.Status));
            Assert.Equal("Sal", Assert.Single(ordem.Itens).NomeInsumo);
        }

        [Fact]
        public async Task Criar_sem_a_lista_de_itens_e_aceito()
        {
            Assert.True((await _servico.CriarAsync(new CriarOrdemRequest("Pão", null))).Sucesso);
        }

        [Fact]
        public async Task Criar_invalida_nao_grava()
        {
            var resultado = await _servico.CriarAsync(new CriarOrdemRequest("", null));

            Assert.Equal(TipoFalha.Validacao, resultado.Falha);
            Assert.Empty(_repositorio.Ordens);
        }

        [Fact]
        public async Task Obter_devolve_a_ordem_ou_nao_encontrado()
        {
            var ordem = Semear();

            Assert.Equal(ordem.Id, (await _servico.ObterAsync(ordem.Id)).Valor!.Id);
            Assert.Equal(TipoFalha.NaoEncontrado, (await _servico.ObterAsync(99)).Falha);
        }

        [Fact]
        public async Task Listar_limita_o_tamanho_da_pagina()
        {
            for (var i = 0; i < 60; i++)
                Semear();

            var pagina = await _servico.ListarAsync(0, 5000);

            Assert.Equal((1, 50, 60, 50), (pagina.Pagina, pagina.Tamanho, pagina.Total, pagina.Itens.Count));
        }

        [Fact]
        public async Task Cancelar_muda_o_status_uma_vez_so()
        {
            var ordem = Semear();

            Assert.Equal(StatusOrdem.Cancelada, (await _servico.CancelarAsync(ordem.Id)).Valor!.Status);
            Assert.Equal(TipoFalha.Conflito, (await _servico.CancelarAsync(ordem.Id)).Falha);
            Assert.Equal(TipoFalha.NaoEncontrado, (await _servico.CancelarAsync(99)).Falha);
        }

        [Theory]
        [InlineData(false, TipoFalha.Conflito)]
        [InlineData(true, TipoFalha.NaoEncontrado)]
        public async Task Cancelar_perdendo_a_corrida_nao_e_sucesso(bool excluida, TipoFalha esperada)
        {
            var ordem = Semear();
            _repositorio.ConcorrenciaAoSalvar = new ConcorrenciaException(excluida, new Exception());

            Assert.Equal(esperada, (await _servico.CancelarAsync(ordem.Id)).Falha);
        }
    }
}
