using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace OrdensProducao.Api.Tests.Integracao
{
    public class InsumosApiTests : IDisposable
    {
        private const string Rota = "/api/insumos";
        private readonly ApiFactory _factory = new();
        private readonly HttpClient _client;

        public InsumosApiTests()
        {
            _client = _factory.CriarClienteAutenticado();
            _factory.CriarBanco();
        }

        public void Dispose() => _factory.Dispose();

        private Task<HttpResponseMessage> Criar(string nome, string unidade = "Kg", decimal custo = 1m) =>
            _client.PostAsJsonAsync(Rota, new { nome, unidadeMedida = unidade, custo });

        [Fact]
        public async Task Post_valido_responde_201_com_o_insumo_e_ignora_o_id_enviado()
        {
            var resposta = await _client.PostAsJsonAsync(Rota, new { id = 999, nome = " Farinha ", unidadeMedida = "kg", custo = 4.5m });

            Assert.Equal(HttpStatusCode.Created, resposta.StatusCode);
            var corpo = await resposta.Content.ReadFromJsonAsync<JsonElement>();
            Assert.Equal(1, corpo.GetProperty("id").GetInt32());
            Assert.Equal("Farinha", corpo.GetProperty("nome").GetString());
            Assert.Equal("Kg", corpo.GetProperty("unidadeMedida").GetString());
            Assert.Equal("/api/Insumos/1", resposta.Headers.Location?.AbsolutePath);
        }

        [Fact]
        public async Task Post_invalido_responde_400_em_problem_details_com_erro_por_campo()
        {
            var resposta = await Criar("A", "Litro", 1.234m);

            Assert.Equal(HttpStatusCode.BadRequest, resposta.StatusCode);
            Assert.Equal("application/problem+json", resposta.Content.Headers.ContentType?.MediaType);

            var erros = (await resposta.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("errors");
            Assert.Equal("O nome deve ter entre 2 e 100 caracteres.", erros.GetProperty("nome")[0].GetString());
            Assert.StartsWith("Unidade de medida inválida", erros.GetProperty("unidadeMedida")[0].GetString());
            Assert.Equal("O custo deve ter no máximo 2 casas decimais.", erros.GetProperty("custo")[0].GetString());
        }

        [Fact]
        public async Task Post_com_tipo_errado_no_json_responde_400_em_portugues()
        {
            var conteudo = new StringContent("""{"nome":"Sal","unidadeMedida":"Kg","custo":"abc"}""",
                System.Text.Encoding.UTF8, "application/json");

            var resposta = await _client.PostAsync(Rota, conteudo);

            Assert.Equal(HttpStatusCode.BadRequest, resposta.StatusCode);
            var erros = (await resposta.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("errors");
            Assert.Equal("Valor em formato inválido.", erros.GetProperty("custo")[0].GetString());
        }

        [Fact]
        public async Task Post_com_nome_repetido_em_outra_caixa_responde_409()
        {
            await Criar("Farinha");

            var resposta = await Criar("FARINHA");

            Assert.Equal(HttpStatusCode.Conflict, resposta.StatusCode);
            Assert.Equal("application/problem+json", resposta.Content.Headers.ContentType?.MediaType);
        }

        [Fact]
        public async Task Put_de_insumo_excluido_responde_404()
        {
            await Criar("Farinha");
            await _client.DeleteAsync($"{Rota}/1");

            var resposta = await _client.PutAsJsonAsync($"{Rota}/1", new { nome = "Farinha", unidadeMedida = "Kg", custo = 2m });

            Assert.Equal(HttpStatusCode.NotFound, resposta.StatusCode);
        }

        [Fact]
        public async Task Put_valido_altera_o_insumo()
        {
            await Criar("Farinha");

            var resposta = await _client.PutAsJsonAsync($"{Rota}/1", new { nome = "Farinha integral", unidadeMedida = "g", custo = 0.75m });

            Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);
            var corpo = await resposta.Content.ReadFromJsonAsync<JsonElement>();
            Assert.Equal("Farinha integral", corpo.GetProperty("nome").GetString());
            Assert.Equal(0.75m, corpo.GetProperty("custo").GetDecimal());
        }

        [Fact]
        public async Task Get_busca_e_pagina_no_servidor()
        {
            foreach (var nome in new[] { "Sal", "Farinha de trigo", "Açúcar", "Farinha integral", "Fermento" })
                await Criar(nome);

            var pagina = await _client.GetFromJsonAsync<JsonElement>($"{Rota}?busca=FARINHA&pagina=1&tamanho=1");

            Assert.Equal(2, pagina.GetProperty("total").GetInt32());
            Assert.Equal(1, pagina.GetProperty("pagina").GetInt32());
            Assert.Equal(1, pagina.GetProperty("tamanho").GetInt32());
            Assert.Equal("Farinha de trigo", pagina.GetProperty("itens")[0].GetProperty("nome").GetString());
        }

        [Fact]
        public async Task Get_limita_o_tamanho_da_pagina_a_50()
        {
            var pagina = await _client.GetFromJsonAsync<JsonElement>($"{Rota}?tamanho=1000");

            Assert.Equal(50, pagina.GetProperty("tamanho").GetInt32());
        }

        [Fact]
        public async Task Delete_remove_e_segundo_delete_responde_404()
        {
            await Criar("Farinha");

            Assert.Equal(HttpStatusCode.NoContent, (await _client.DeleteAsync($"{Rota}/1")).StatusCode);
            Assert.Equal(HttpStatusCode.NotFound, (await _client.DeleteAsync($"{Rota}/1")).StatusCode);
        }
    }
}
