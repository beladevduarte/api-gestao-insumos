using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace OrdensProducao.Api.Tests.Integracao
{
    // ETag e If-Match pelo HTTP. As corridas de verdade estão em SqlServerTests.
    public class ConcorrenciaApiTests : IDisposable
    {
        private readonly ApiFactory _factory = new();
        private readonly HttpClient _client;

        public ConcorrenciaApiTests()
        {
            _client = _factory.CriarClienteAutenticado();
            _factory.CriarBanco();
        }

        public void Dispose() => _factory.Dispose();

        private static object Corpo(decimal custo) => new { nome = "Farinha", unidadeMedida = "Kg", custo };

        private Task<HttpResponseMessage> Enviar(HttpMethod metodo, Uri rota, string? ifMatch, object? corpo = null)
        {
            var requisicao = new HttpRequestMessage(metodo, rota);
            if (corpo is not null)
                requisicao.Content = JsonContent.Create(corpo);
            if (ifMatch is not null)
                requisicao.Headers.TryAddWithoutValidation("If-Match", ifMatch);
            return _client.SendAsync(requisicao);
        }

        private async Task<(Uri Rota, string ETag)> Criar()
        {
            var resposta = await _client.PostAsJsonAsync("/api/insumos", Corpo(1m));
            Assert.Equal(HttpStatusCode.Created, resposta.StatusCode);
            return (resposta.Headers.Location!, resposta.Headers.ETag!.ToString());
        }

        [Fact]
        public async Task Segunda_edicao_com_o_mesmo_etag_e_412_e_nao_grava()
        {
            var (rota, etag) = await Criar();

            var primeira = await Enviar(HttpMethod.Put, rota, etag, Corpo(5m));
            var segunda = await Enviar(HttpMethod.Put, rota, etag, Corpo(9m));

            Assert.Equal(HttpStatusCode.OK, primeira.StatusCode);
            Assert.NotEqual(etag, primeira.Headers.ETag!.ToString());
            Assert.Equal(HttpStatusCode.PreconditionFailed, segunda.StatusCode);
            Assert.Equal("application/problem+json", segunda.Content.Headers.ContentType?.MediaType);

            var atual = await _client.GetAsync(rota);
            Assert.Equal(primeira.Headers.ETag, atual.Headers.ETag);
            Assert.Equal(5m, (await atual.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("custo").GetDecimal());
        }

        [Theory]
        [InlineData(null)]
        [InlineData("*")]
        public async Task Sem_condicao_a_edicao_continua_funcionando(string? ifMatch)
        {
            var (rota, _) = await Criar();

            Assert.Equal(HttpStatusCode.OK, (await Enviar(HttpMethod.Put, rota, ifMatch, Corpo(2m))).StatusCode);
        }

        [Theory]
        [InlineData("1")]
        [InlineData("W/\"1\"")]
        [InlineData("\"abc\"")]
        [InlineData("\"-1\"")]
        [InlineData("\"")]
        public async Task Etag_que_a_api_nunca_emitiu_e_412(string ifMatch)
        {
            var (rota, _) = await Criar();

            Assert.Equal(HttpStatusCode.PreconditionFailed, (await Enviar(HttpMethod.Put, rota, ifMatch, Corpo(2m))).StatusCode);
        }

        [Fact]
        public async Task Excluir_so_com_o_etag_atual()
        {
            var (rota, etag) = await Criar();
            var novo = (await Enviar(HttpMethod.Put, rota, etag, Corpo(2m))).Headers.ETag!.ToString();

            Assert.Equal(HttpStatusCode.PreconditionFailed, (await Enviar(HttpMethod.Delete, rota, etag)).StatusCode);
            Assert.Equal(HttpStatusCode.NoContent, (await Enviar(HttpMethod.Delete, rota, novo)).StatusCode);
        }
    }
}
