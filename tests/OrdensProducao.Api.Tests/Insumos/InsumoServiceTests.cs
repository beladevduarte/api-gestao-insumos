using OrdensProducao.Api.Dtos;
using OrdensProducao.Api.Models;
using OrdensProducao.Api.Servicos;
using OrdensProducao.Api.Tests.Fakes;

namespace OrdensProducao.Api.Tests.Insumos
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
        public async Task Criar_quando_o_banco_recusa_o_nome_por_corrida_e_conflito()
        {
            _repositorio.BancoRecusaNomeAoSalvar = true;

            var resultado = await _servico.CriarAsync(new InsumoRequest("Farinha", "Kg", 1m));

            Assert.Equal(TipoFalha.Conflito, resultado.Falha);
        }

        [Fact]
        public async Task Atualizar_quando_o_banco_recusa_o_nome_por_corrida_e_conflito()
        {
            _repositorio.Com(Novo("Farinha"));
            _repositorio.BancoRecusaNomeAoSalvar = true;

            var resultado = await _servico.AtualizarAsync(1, new InsumoRequest("Sal", "Kg", 1m));

            Assert.Equal(TipoFalha.Conflito, resultado.Falha);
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

            var pagina = await _servico.ListarAsync(null, 1, 10);

            Assert.Equal(new[] { "Açúcar", "Farinha", "Sal" }, pagina.Itens.Select(i => i.Nome));
            Assert.Equal(3, pagina.Total);
        }

        [Fact]
        public async Task Listar_pagina_os_resultados()
        {
            for (var i = 1; i <= 25; i++)
                _repositorio.Com(Novo($"Insumo {i:00}"));

            var pagina = await _servico.ListarAsync(null, 3, 10);

            Assert.Equal(25, pagina.Total);
            Assert.Equal(3, pagina.Pagina);
            Assert.Equal(10, pagina.Tamanho);
            Assert.Equal(new[] { "Insumo 21", "Insumo 22", "Insumo 23", "Insumo 24", "Insumo 25" },
                pagina.Itens.Select(i => i.Nome));
        }

        [Theory]
        [InlineData("far")]
        [InlineData("FAR")]
        [InlineData("  Farinha ")]
        public async Task Listar_busca_no_nome_sem_diferenciar_caixa(string busca)
        {
            _repositorio.Com(Novo("Farinha de trigo"), Novo("Sal"), Novo("Farinha integral"));

            var pagina = await _servico.ListarAsync(busca, 1, 10);

            Assert.Equal(2, pagina.Total);
            Assert.All(pagina.Itens, i => Assert.StartsWith("Farinha", i.Nome));
        }

        [Theory]
        [InlineData(0, 10, 1, 10)]
        [InlineData(-5, 10, 1, 10)]
        [InlineData(1, 0, 1, InsumoService.TamanhoPadrao)]
        [InlineData(1, 500, 1, InsumoService.TamanhoMaximo)]
        [InlineData(2, 50, 2, 50)]
        public async Task Listar_ajusta_pagina_e_tamanho_fora_da_faixa(int pagina, int tamanho, int paginaEsperada, int tamanhoEsperado)
        {
            var resultado = await _servico.ListarAsync(null, pagina, tamanho);

            Assert.Equal(paginaEsperada, resultado.Pagina);
            Assert.Equal(tamanhoEsperado, resultado.Tamanho);
        }

        [Fact]
        public async Task Listar_pagina_alem_do_fim_vem_vazia_com_o_total()
        {
            _repositorio.Com(Novo("Sal"));

            var pagina = await _servico.ListarAsync(null, 5, 10);

            Assert.Empty(pagina.Itens);
            Assert.Equal(1, pagina.Total);
        }

        // (pagina - 1) * tamanho estourava o int e ficava negativo: o SQL Server recusava com erro 500.
        [Fact]
        public async Task Listar_pagina_gigante_vem_vazia_com_o_total()
        {
            _repositorio.Com(Novo("Sal"));

            var pagina = await _servico.ListarAsync(null, int.MaxValue, 10);

            Assert.Empty(pagina.Itens);
            Assert.Equal(1, pagina.Total);
        }
    }
}
