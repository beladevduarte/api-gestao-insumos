using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.Extensions.DependencyInjection;
using OrdensProducao.Api.Data;
using OrdensProducao.Api.Dtos;
using OrdensProducao.Api.Seguranca;

namespace OrdensProducao.Api.Tests.Integracao
{
    // Roda só com TESTES_SQLSERVER definida (connection string sem banco). No CI ela sempre está.
    public sealed class FatoSqlServerAttribute : FactAttribute
    {
        public const string Variavel = "TESTES_SQLSERVER";

        public FatoSqlServerAttribute()
        {
            if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable(Variavel)))
                Skip = $"Defina {Variavel} para rodar contra um SQL Server.";
        }
    }

    // Cria um banco com nome único pelas migrations de verdade e apaga no fim.
    public class SqlServerFactory : WebApplicationFactory<Program>
    {
        private const string Senha = "senha-dos-testes";

        public string ConnectionString { get; } = MontarConnectionString();

        private static string MontarConnectionString()
        {
            var servidor = Environment.GetEnvironmentVariable(FatoSqlServerAttribute.Variavel);
            return string.IsNullOrWhiteSpace(servidor) ? "nao-usada" : new SqlConnectionStringBuilder(servidor)
            {
                InitialCatalog = $"InsumosDb_Testes_{Guid.NewGuid():N}"
            }.ConnectionString;
        }

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseEnvironment("Testing");
            builder.UseSetting("ConnectionStrings:DefaultConnection", ConnectionString);
            builder.UseSetting("Auth:Usuario", "teste");
            builder.UseSetting("Auth:SenhaHash", LoginService.GerarHash(Senha));
            builder.UseSetting("Auth:ChaveJwt", "chave-dos-testes-com-mais-de-32-caracteres");
            builder.UseSetting("RateLimit:EscritasPorMinuto", "100000");
            builder.UseSetting("RateLimit:RequisicoesPorMinuto", "100000");
        }

        public HttpClient CriarClienteAutenticado()
        {
            var cliente = CreateClient();
            var token = Services.GetRequiredService<LoginService>().Entrar(new LoginRequest("teste", Senha))!.Token;
            cliente.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
            return cliente;
        }

        public AppDbContext NovoContexto(string? connectionString = null) =>
            new(new DbContextOptionsBuilder<AppDbContext>().UseSqlServer(connectionString ?? ConnectionString).Options);

        protected override void Dispose(bool disposing)
        {
            base.Dispose(disposing);
            if (!disposing || ConnectionString == "nao-usada")
                return;

            using var contexto = NovoContexto();
            contexto.Database.EnsureDeleted();
        }
    }

    // O que o SQLite em memória não mostra: corridas entre conexões, índice único, migrations e colunas reais.
    public class SqlServerTests : IClassFixture<SqlServerFactory>
    {
        private const int Rodadas = 10;
        private const int Simultaneas = 8;
        private readonly SqlServerFactory _factory;

        public SqlServerTests(SqlServerFactory factory)
        {
            _factory = factory;
        }

        private static string NomeUnico() => $"Insumo {Guid.NewGuid():N}";

        private static object Insumo(string nome, decimal custo = 1m) => new { nome, unidadeMedida = "Kg", custo };

        private static async Task<HttpStatusCode[]> AoMesmoTempo(Func<int, Task<HttpResponseMessage>> requisicao)
        {
            var respostas = await Task.WhenAll(Enumerable.Range(0, Simultaneas).Select(i => Task.Run(() => requisicao(i))));
            return respostas.Select(r => r.StatusCode).ToArray();
        }

        private static async Task<(string Rota, string ETag)> Criar(HttpClient cliente)
        {
            var resposta = await cliente.PostAsJsonAsync("/api/insumos", Insumo(NomeUnico()));
            resposta.EnsureSuccessStatusCode();
            return (resposta.Headers.Location!.ToString(), resposta.Headers.ETag!.ToString());
        }

        private static void SoUmVenceu(HttpStatusCode[] status, HttpStatusCode sucesso, HttpStatusCode falha)
        {
            Assert.Single(status, s => s == sucesso);
            Assert.All(status.Where(s => s != sucesso), s => Assert.Equal(falha, s));
        }

        [FatoSqlServer]
        public async Task Cadastros_simultaneos_do_mesmo_nome_so_um_grava()
        {
            var cliente = _factory.CriarClienteAutenticado();
            for (var r = 0; r < Rodadas; r++)
            {
                var nome = NomeUnico();
                SoUmVenceu(await AoMesmoTempo(i => cliente.PostAsJsonAsync("/api/insumos",
                    Insumo(i % 2 == 0 ? nome : nome.ToUpperInvariant()))), HttpStatusCode.Created, HttpStatusCode.Conflict);
            }
        }

        [FatoSqlServer]
        public async Task Exclusoes_simultaneas_so_uma_exclui_e_nenhuma_da_500()
        {
            var cliente = _factory.CriarClienteAutenticado();
            for (var r = 0; r < Rodadas; r++)
            {
                var (rota, _) = await Criar(cliente);
                SoUmVenceu(await AoMesmoTempo(_ => cliente.DeleteAsync(rota)), HttpStatusCode.NoContent, HttpStatusCode.NotFound);
            }
        }

        [FatoSqlServer]
        public async Task Edicoes_simultaneas_com_o_mesmo_etag_so_uma_grava()
        {
            var cliente = _factory.CriarClienteAutenticado();
            for (var r = 0; r < Rodadas; r++)
            {
                var (rota, etag) = await Criar(cliente);
                var status = await AoMesmoTempo(i =>
                {
                    var requisicao = new HttpRequestMessage(HttpMethod.Put, rota) { Content = JsonContent.Create(Insumo(NomeUnico(), i + 1)) };
                    requisicao.Headers.Add("If-Match", etag);
                    return cliente.SendAsync(requisicao);
                });
                SoUmVenceu(status, HttpStatusCode.OK, HttpStatusCode.PreconditionFailed);
            }
        }

        [FatoSqlServer]
        public async Task Cancelamentos_simultaneos_so_um_cancela()
        {
            var cliente = _factory.CriarClienteAutenticado();
            for (var r = 0; r < Rodadas; r++)
            {
                var criada = await cliente.PostAsJsonAsync("/api/ordemproducao", new { descricao = "Pão" });
                var id = (await criada.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetInt32();
                SoUmVenceu(await AoMesmoTempo(_ => cliente.PutAsync($"/api/ordemproducao/{id}/cancelar", null)),
                    HttpStatusCode.OK, HttpStatusCode.Conflict);
            }
        }

        [FatoSqlServer]
        public async Task Valores_no_limite_cabem_nas_colunas()
        {
            var cliente = _factory.CriarClienteAutenticado();

            var insumo = await cliente.PostAsJsonAsync("/api/insumos",
                new { nome = NomeUnico().PadRight(100, 'x'), unidadeMedida = "mL", custo = 999_999_999.99m });
            var ordem = await cliente.PostAsJsonAsync("/api/ordemproducao", new
            {
                descricao = new string('d', 200),
                itens = new[] { new { nomeInsumo = new string('i', 100), quantidade = 999_999_999.9999m } }
            });

            Assert.Equal(HttpStatusCode.Created, insumo.StatusCode);
            Assert.Equal(HttpStatusCode.Created, ordem.StatusCode);
            var lida = await cliente.GetFromJsonAsync<JsonElement>(ordem.Headers.Location);
            Assert.Equal(999_999_999.9999m, lida.GetProperty("itens")[0].GetProperty("quantidade").GetDecimal());
        }

        [FatoSqlServer]
        public async Task Banco_da_migration_original_e_atualizado_sem_perder_dados()
        {
            var banco = new SqlConnectionStringBuilder(_factory.ConnectionString);
            banco.InitialCatalog += "_Antigo";
            await using var contexto = _factory.NovoContexto(banco.ConnectionString);
            try
            {
                var migrador = contexto.GetService<IMigrator>();
                await migrador.MigrateAsync("20260306105255_Inicial");
                await contexto.Database.ExecuteSqlRawAsync("""
                    INSERT INTO Ordens (Descricao, Status) VALUES (N'Pão antigo', N'Pendente');
                    INSERT INTO ItensReceita (OrdemProducaoId, NomeInsumo, Quantidade) VALUES (SCOPE_IDENTITY(), N'Sal', 1.25);
                    """);

                await migrador.MigrateAsync("20261215222928_AdicionaInsumos");
                await contexto.Database.ExecuteSqlRawAsync(
                    "INSERT INTO Insumos (Nome, UnidadeMedida, Custo) VALUES (N'Açúcar', N'Kg', 3.99)");

                await migrador.MigrateAsync();

                var ordem = await contexto.Ordens.Include(o => o.Itens).SingleAsync();
                Assert.Equal(("Pão antigo", 1.25m), (ordem.Descricao, ordem.Itens.Single().Quantidade));
                Assert.Equal(1, (await contexto.Insumos.SingleAsync()).Versao);
                Assert.Empty(await contexto.Database.GetPendingMigrationsAsync());
            }
            finally
            {
                await contexto.Database.EnsureDeletedAsync();
            }
        }
    }
}
