using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using OrdensProducao.Api.Models;

namespace OrdensProducao.Api.Tests.Integracao
{
    // Cada teste cobre um bug encontrado no OrdemProducaoController (ver DECISOES.md).
    public class OrdemProducaoApiTests : IDisposable
    {
        private const string Rota = "/api/ordemproducao";
        private readonly ApiFactory _factory = new();
        private readonly HttpClient _client;

        public OrdemProducaoApiTests()
        {
            _client = _factory.CriarClienteAutenticado();
            _factory.CriarBanco();
        }

        public void Dispose() => _factory.Dispose();

        // Grava direto no banco, sem passar pelo POST, para o teste não depender de outro bug.
        private int Semear(string descricao, int itens = 0) => _factory.ComBanco(db =>
        {
            var ordem = new OrdemProducao { Descricao = descricao };
            for (var i = 0; i < itens; i++)
                ordem.Itens.Add(new ItemReceita { NomeInsumo = "Sal", Quantidade = 1m });
            db.Ordens.Add(ordem);
            db.SaveChanges();
            return ordem.Id;
        });

        private async Task<JsonElement> CriarOrdem(object corpo)
        {
            var resposta = await _client.PostAsJsonAsync(Rota, corpo);
            Assert.True(resposta.IsSuccessStatusCode, await resposta.Content.ReadAsStringAsync());
            return await resposta.Content.ReadFromJsonAsync<JsonElement>();
        }

        // Bug 1: SaveChangesAsync sem await.
        [Fact]
        public async Task Criar_ordem_grava_antes_de_responder()
        {
            var ordem = await CriarOrdem(new
            {
                descricao = "Pão francês",
                itens = new[] { new { nomeInsumo = "Farinha", quantidade = 2.5m } }
            });

            Assert.True(ordem.GetProperty("id").GetInt32() > 0);
            Assert.Equal(1, _factory.ComBanco(db => db.Ordens.Count()));
            Assert.Equal(1, _factory.ComBanco(db => db.ItensReceita.Count()));
        }

        // Bug 2: cancelar uma ordem que não existe dava NullReferenceException (500).
        [Fact]
        public async Task Cancelar_ordem_inexistente_responde_404()
        {
            var resposta = await _client.PutAsync($"{Rota}/999/cancelar", null);

            Assert.Equal(HttpStatusCode.NotFound, resposta.StatusCode);
            Assert.Equal("application/problem+json", resposta.Content.Headers.ContentType?.MediaType);
        }

        // Bug 3: o POST recebia a entidade, então o cliente escolhia Id e Status.
        [Fact]
        public async Task Criar_ordem_ignora_id_e_status_enviados_pelo_cliente()
        {
            var ordem = await CriarOrdem(new { id = 500, descricao = "Bolo", status = "Cancelada" });

            Assert.Equal("Pendente", ordem.GetProperty("status").GetString());
            Assert.NotEqual(500, ordem.GetProperty("id").GetInt32());
        }

        // Bug 4: a listagem fazia uma consulta de itens para cada ordem (N+1).
        [Fact]
        public async Task Listar_ordens_nao_faz_uma_consulta_por_ordem()
        {
            for (var i = 1; i <= 5; i++)
                Semear($"Ordem {i}", itens: 1);

            _factory.Consultas.Zerar();
            var ordens = (await _client.GetFromJsonAsync<JsonElement>(Rota)).GetProperty("itens");

            Assert.Equal(5, ordens.GetArrayLength());
            Assert.All(ordens.EnumerateArray(), o => Assert.Equal(1, o.GetProperty("itens").GetArrayLength()));
            Assert.True(_factory.Consultas.Total <= 2, $"Foram feitas {_factory.Consultas.Total} consultas.");
        }

        [Fact]
        public async Task Listar_ordens_devolve_uma_pagina_com_o_total()
        {
            for (var i = 1; i <= 12; i++)
                Semear($"Ordem {i}", itens: 2);

            var pagina = await _client.GetFromJsonAsync<JsonElement>($"{Rota}?pagina=2&tamanho=10");

            Assert.Equal(12, pagina.GetProperty("total").GetInt32());
            Assert.Equal(new[] { "Ordem 11", "Ordem 12" },
                pagina.GetProperty("itens").EnumerateArray().Select(o => o.GetProperty("descricao").GetString()));
            Assert.All(pagina.GetProperty("itens").EnumerateArray(), o => Assert.Equal(2, o.GetProperty("itens").GetArrayLength()));
        }

        // Bug 5: dava para cancelar a mesma ordem várias vezes.
        [Fact]
        public async Task Cancelar_ordem_ja_cancelada_responde_409()
        {
            var id = Semear("Torta");

            var primeira = await _client.PutAsync($"{Rota}/{id}/cancelar", null);
            var segunda = await _client.PutAsync($"{Rota}/{id}/cancelar", null);

            Assert.Equal(HttpStatusCode.OK, primeira.StatusCode);
            Assert.Equal(HttpStatusCode.Conflict, segunda.StatusCode);
        }

        // Bug 6: nenhuma validação; ordem sem descrição e item com quantidade negativa eram aceitos.
        [Fact]
        public async Task Criar_ordem_invalida_responde_400_com_erros_por_campo()
        {
            var resposta = await _client.PostAsJsonAsync(Rota, new
            {
                descricao = "",
                itens = new[] { new { nomeInsumo = "Farinha", quantidade = -1m } }
            });

            Assert.Equal(HttpStatusCode.BadRequest, resposta.StatusCode);
            var erros = (await resposta.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("errors");
            Assert.True(erros.TryGetProperty("descricao", out _));
            Assert.True(erros.TryGetProperty("itens[0].quantidade", out _));
            Assert.Equal(0, _factory.ComBanco(db => db.Ordens.Count()));
        }
    }
}
