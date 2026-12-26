using System.Data.Common;
using System.Net.Http.Headers;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using OrdensProducao.Api.Data;
using OrdensProducao.Api.Dtos;
using OrdensProducao.Api.Seguranca;

namespace OrdensProducao.Api.Tests.Integracao
{
    // Sobe a API de verdade em memória, trocando o SQL Server por SQLite em memória.
    // Cada instância tem o próprio banco, então os testes não interferem entre si.
    public class ApiFactory : WebApplicationFactory<Program>
    {
        public const string Usuario = "teste";
        public const string Senha = "senha-dos-testes";
        public const string ChaveJwt = "chave-dos-testes-com-mais-de-32-caracteres";
        private static readonly string SenhaHash = LoginService.GerarHash(Senha);

        private readonly SqliteConnection _conexao = new("DataSource=:memory:");
        private readonly (string Chave, string Valor)[] _configuracoes;

        // Configurações extras por teste, por exemplo um limite de requisições baixo.
        public ApiFactory(params (string Chave, string Valor)[] configuracoes)
        {
            _configuracoes = configuracoes;
        }

        public ContadorDeConsultas Consultas { get; } = new();

        // Aponta para um banco que não abre, como numa queda.
        public bool SemBanco { get; init; }

        // Permite trocar um serviço da API por outro só naquele teste.
        public Action<IServiceCollection>? TrocarServicos { get; init; }

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseEnvironment("Testing");
            builder.UseSetting("ConnectionStrings:DefaultConnection", "nao-usada-nos-testes");
            builder.UseSetting("Database:AplicarMigrationsAoIniciar", "false");
            builder.UseSetting("Auth:Usuario", Usuario);
            builder.UseSetting("Auth:SenhaHash", SenhaHash);
            builder.UseSetting("Auth:ChaveJwt", ChaveJwt);
            // Os testes comuns fazem muitas escritas seguidas; os de limite configuram o próprio valor.
            builder.UseSetting("RateLimit:LoginPorMinuto", "1000");
            builder.UseSetting("RateLimit:EscritasPorMinuto", "1000");
            builder.UseSetting("RateLimit:RequisicoesPorMinuto", "1000");
            foreach (var (chave, valor) in _configuracoes)
                builder.UseSetting(chave, valor);

            builder.ConfigureTestServices(services =>
            {
                TrocarServicos?.Invoke(services);
                services.RemoveAll<DbContextOptions<AppDbContext>>();
                // Desde o EF Core 9, cada AddDbContext soma a sua configuração: sem isto, ficariam os dois bancos.
                services.RemoveAll<IDbContextOptionsConfiguration<AppDbContext>>();

                if (SemBanco)
                {
                    services.AddDbContext<AppDbContext>(options =>
                        options.UseSqlite("DataSource=pasta-que-nao-existe/banco.db;Mode=ReadOnly"));
                    return;
                }

                _conexao.Open();
                services.AddDbContext<AppDbContext>(options => options
                    .UseSqlite(_conexao)
                    // O SQL Server de verdade responde pela rede; o SQLite em memória responde
                    // na hora. O atraso faz o teste enxergar um SaveChangesAsync sem await.
                    .AddInterceptors(new AtrasoAoSalvar(), Consultas));
            });
        }

        public string GerarToken() =>
            Services.GetRequiredService<LoginService>().Entrar(new LoginRequest(Usuario, Senha))!.Token;

        public HttpClient CriarClienteAutenticado()
        {
            var cliente = CreateClient();
            cliente.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", GerarToken());
            return cliente;
        }

        public void CriarBanco()
        {
            using var scope = Services.CreateScope();
            scope.ServiceProvider.GetRequiredService<AppDbContext>().Database.EnsureCreated();
        }

        public T ComBanco<T>(Func<AppDbContext, T> acao)
        {
            using var scope = Services.CreateScope();
            return acao(scope.ServiceProvider.GetRequiredService<AppDbContext>());
        }

        protected override void Dispose(bool disposing)
        {
            base.Dispose(disposing);
            if (disposing)
                _conexao.Dispose();
        }
    }

    public class AtrasoAoSalvar : SaveChangesInterceptor
    {
        public override async ValueTask<InterceptionResult<int>> SavingChangesAsync(
            DbContextEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default)
        {
            await Task.Delay(50, cancellationToken);
            return result;
        }
    }

    public class ContadorDeConsultas : DbCommandInterceptor
    {
        private int _total;
        public int Total => _total;
        public void Zerar() => Interlocked.Exchange(ref _total, 0);

        public override ValueTask<InterceptionResult<DbDataReader>> ReaderExecutingAsync(
            DbCommand command, CommandEventData eventData, InterceptionResult<DbDataReader> result,
            CancellationToken cancellationToken = default)
        {
            Interlocked.Increment(ref _total);
            return base.ReaderExecutingAsync(command, eventData, result, cancellationToken);
        }
    }
}
