using System.Data.Common;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using ZCK.OrdensProducao.Api.Data;

namespace ZCK.OrdensProducao.Api.Tests.Integracao
{
    // Sobe a API de verdade em memória, trocando o SQL Server por SQLite em memória.
    // Cada instância tem o próprio banco, então os testes não interferem entre si.
    public class ApiFactory : WebApplicationFactory<Program>
    {
        private readonly SqliteConnection _conexao = new("DataSource=:memory:");

        public ContadorDeConsultas Consultas { get; } = new();

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseEnvironment("Testing");
            builder.UseSetting("ConnectionStrings:DefaultConnection", "nao-usada-nos-testes");
            builder.UseSetting("Database:AplicarMigrationsAoIniciar", "false");

            builder.ConfigureTestServices(services =>
            {
                services.RemoveAll<DbContextOptions<AppDbContext>>();

                _conexao.Open();
                services.AddDbContext<AppDbContext>(options => options
                    .UseSqlite(_conexao)
                    // O SQL Server de verdade responde pela rede; o SQLite em memória responde
                    // na hora. O atraso faz o teste enxergar um SaveChangesAsync sem await.
                    .AddInterceptors(new AtrasoAoSalvar(), Consultas));
            });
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
