using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using OrdensProducao.Api.Data;

namespace OrdensProducao.Api.Tests.Integracao
{
    // Saúde, erros sem corpo e identificação do cliente atrás de proxy.
    public class OperacaoApiTests
    {
        [Fact]
        public async Task Com_o_banco_no_ar_live_e_ready_respondem_200()
        {
            using var factory = new ApiFactory();
            factory.CriarBanco();
            var cliente = factory.CreateClient();

            Assert.Equal(HttpStatusCode.OK, (await cliente.GetAsync("/health/live")).StatusCode);
            Assert.Equal(HttpStatusCode.OK, (await cliente.GetAsync("/health/ready")).StatusCode);
        }

        [Fact]
        public async Task Com_o_banco_fora_so_o_ready_falha()
        {
            using var factory = new ApiFactory { SemBanco = true };
            var cliente = factory.CreateClient();

            Assert.Equal(HttpStatusCode.OK, (await cliente.GetAsync("/health/live")).StatusCode);
            Assert.Equal(HttpStatusCode.ServiceUnavailable, (await cliente.GetAsync("/health/ready")).StatusCode);
        }

        [Theory]
        [InlineData("GET", "/api/nao-existe", HttpStatusCode.NotFound, "Endereço não encontrado.")]
        [InlineData("PATCH", "/api/insumos", HttpStatusCode.MethodNotAllowed, "Método não aceito neste endereço.")]
        public async Task Rota_ou_metodo_errado_tambem_responde_problem_json(string metodo, string rota, HttpStatusCode esperado, string titulo)
        {
            using var factory = new ApiFactory();

            var resposta = await factory.CreateClient().SendAsync(new HttpRequestMessage(new HttpMethod(metodo), rota));

            Assert.Equal(esperado, resposta.StatusCode);
            Assert.Equal("application/problem+json", resposta.Content.Headers.ContentType?.MediaType);
            Assert.Equal(titulo, (await resposta.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("title").GetString());
        }

        [Fact]
        public async Task Leitura_tambem_tem_limite_e_a_verificacao_de_saude_nao()
        {
            using var factory = new ApiFactory(("RateLimit:RequisicoesPorMinuto", "2"));
            factory.CriarBanco();
            var cliente = factory.CreateClient();

            Assert.Equal(HttpStatusCode.OK, (await cliente.GetAsync("/api/insumos")).StatusCode);
            Assert.Equal(HttpStatusCode.OK, (await cliente.GetAsync("/api/ordemproducao")).StatusCode);
            Assert.Equal(HttpStatusCode.TooManyRequests, (await cliente.GetAsync("/api/insumos")).StatusCode);
            Assert.Equal(HttpStatusCode.OK, (await cliente.GetAsync("/health/live")).StatusCode);
        }

        [Fact]
        public async Task Swagger_descreve_a_api_e_pede_o_token()
        {
            using var factory = new ApiFactory();
            var cliente = factory.WithWebHostBuilder(b => b.UseEnvironment("Development")).CreateClient();

            var documento = await cliente.GetFromJsonAsync<JsonElement>("/swagger/v1/swagger.json");

            Assert.True(documento.GetProperty("paths").TryGetProperty("/api/Insumos", out _));
            Assert.Equal("bearer", documento.GetProperty("components").GetProperty("securitySchemes")
                .GetProperty("Bearer").GetProperty("scheme").GetString());
            Assert.True(documento.GetProperty("security")[0].TryGetProperty("Bearer", out _));
        }

        // Desde o EF Core 9, Migrate() falha se o modelo tiver mudança sem migration, e a API não subiria.
        [Fact]
        public void Modelo_nao_tem_mudanca_sem_migration()
        {
            using var contexto = new AppDbContext(
                new DbContextOptionsBuilder<AppDbContext>().UseSqlServer("Server=nao-usado").Options);

            Assert.False(contexto.Database.HasPendingModelChanges());
        }

        // Limite de 1 por minuto: o segundo cliente só passa se a API enxergar o IP dele.
        [Theory]
        [InlineData("10.1.2.3", HttpStatusCode.OK)]
        [InlineData("203.0.113.9", HttpStatusCode.TooManyRequests)]
        public async Task Ip_do_cliente_so_vem_do_cabecalho_se_o_proxy_for_confiavel(string ipDaConexao, HttpStatusCode segundo)
        {
            using var factory = new ApiFactory(
                ("RateLimit:RequisicoesPorMinuto", "1"), ("Proxy:RedesConfiaveis:0", "10.0.0.0/8"))
            {
                TrocarServicos = s => s.AddSingleton<IStartupFilter>(new ConexaoVindaDe(ipDaConexao))
            };
            factory.CriarBanco();
            var cliente = factory.CreateClient();

            async Task<HttpStatusCode> Como(string ip)
            {
                var requisicao = new HttpRequestMessage(HttpMethod.Get, "/api/insumos");
                requisicao.Headers.Add("X-Forwarded-For", ip);
                return (await cliente.SendAsync(requisicao)).StatusCode;
            }

            Assert.Equal(HttpStatusCode.OK, await Como("198.51.100.1"));
            Assert.Equal(segundo, await Como("198.51.100.2"));
        }

        private class ConexaoVindaDe : IStartupFilter
        {
            private readonly IPAddress _ip;
            public ConexaoVindaDe(string ip) => _ip = IPAddress.Parse(ip);

            public Action<IApplicationBuilder> Configure(Action<IApplicationBuilder> proximo) => app =>
            {
                app.Use((contexto, seguir) =>
                {
                    contexto.Connection.RemoteIpAddress = _ip;
                    return seguir();
                });
                proximo(app);
            };
        }
    }
}
