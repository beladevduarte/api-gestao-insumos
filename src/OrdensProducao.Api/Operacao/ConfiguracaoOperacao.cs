using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using OpenTelemetry.Metrics;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;
using OrdensProducao.Api.Data;

namespace OrdensProducao.Api.Operacao
{
    // O que quem opera a API precisa: saber se ela está de pé e enxergar o que acontece dentro dela.
    public static class ConfiguracaoOperacao
    {
        private const string EtiquetaPronta = "pronta";

        public static WebApplicationBuilder AdicionarOperacao(this WebApplicationBuilder builder)
        {
            builder.Services.AddHealthChecks()
                .AddDbContextCheck<AppDbContext>("banco", tags: new[] { EtiquetaPronta });

            // Rastreamento e métricas só ligam se houver para onde enviar (variável padrão do OpenTelemetry).
            if (!string.IsNullOrWhiteSpace(builder.Configuration["OTEL_EXPORTER_OTLP_ENDPOINT"]))
            {
                builder.Services.AddOpenTelemetry()
                    .ConfigureResource(recurso => recurso.AddService("ordens-producao-api"))
                    .WithTracing(rastros => rastros
                        .AddAspNetCoreInstrumentation(o => o.Filter = contexto => !contexto.Request.Path.StartsWithSegments("/health"))
                        .AddSqlClientInstrumentation()
                        .AddOtlpExporter())
                    .WithMetrics(metricas => metricas
                        .AddAspNetCoreInstrumentation()
                        .AddOtlpExporter());
            }

            return builder;
        }

        public static void MapearSaude(this WebApplication app)
        {
            // live: o processo responde. Não olha o banco, para uma queda dele não reiniciar a API à toa.
            app.MapHealthChecks("/health/live", new HealthCheckOptions { Predicate = _ => false });
            // ready: pode receber tráfego, porque o banco também responde.
            app.MapHealthChecks("/health/ready", new HealthCheckOptions { Predicate = c => c.Tags.Contains(EtiquetaPronta) });
        }
    }
}
