using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.Mvc;
using Microsoft.IdentityModel.Tokens;

namespace OrdensProducao.Api.Seguranca
{
    public static class ConfiguracaoSeguranca
    {
        public const string PoliticaCors = "Front";
        public const string PoliticaLogin = "login";
        public const string PoliticaEscrita = "escrita";

        // Um insumo ou uma ordem com muitos itens cabe com folga em 64 KB.
        public const long LimiteDoCorpo = 64 * 1024;

        public static WebApplicationBuilder AdicionarSeguranca(this WebApplicationBuilder builder)
        {
            var configuracao = builder.Configuration;

            // Autenticação JWT
            var auth = configuracao.GetSection(AuthOptions.Secao).Get<AuthOptions>() ?? new AuthOptions();
            auth.Validar();
            builder.Services.Configure<AuthOptions>(configuracao.GetSection(AuthOptions.Secao));
            builder.Services.AddSingleton(TimeProvider.System);
            builder.Services.AddSingleton<LoginService>();

            builder.Services
                .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
                .AddJwtBearer(options =>
                {
                    options.MapInboundClaims = false;
                    options.TokenValidationParameters = new TokenValidationParameters
                    {
                        ValidIssuer = auth.Emissor,
                        ValidAudience = auth.Publico,
                        IssuerSigningKey = new SymmetricSecurityKey(auth.ChaveEmBytes()),
                        // Só HS256: recusa "alg: none" e troca de algoritmo.
                        ValidAlgorithms = new[] { SecurityAlgorithms.HmacSha256 },
                        ClockSkew = TimeSpan.FromSeconds(30),
                        NameClaimType = "sub"
                    };
                    options.Events = new JwtBearerEvents
                    {
                        // O 401 padrão vem sem corpo; aqui ele segue o mesmo formato dos outros erros.
                        OnChallenge = async contexto =>
                        {
                            contexto.HandleResponse();
                            contexto.Response.StatusCode = StatusCodes.Status401Unauthorized;
                            await EscreverProblema(contexto.HttpContext, StatusCodes.Status401Unauthorized,
                                "É preciso entrar no sistema para fazer esta operação.");
                        }
                    };
                });
            builder.Services.AddAuthorization();

            // CORS: só a origem do front
            var origens = configuracao.GetSection("Cors:OrigensPermitidas").Get<string[]>() ?? Array.Empty<string>();
            builder.Services.AddCors(options => options.AddPolicy(PoliticaCors, policy => policy
                .WithOrigins(origens)
                .WithMethods("GET", "POST", "PUT", "DELETE")
                .WithHeaders("Content-Type", "Authorization", "If-Match")
                .WithExposedHeaders("ETag", "Location", "Retry-After")));

            // Atrás de um proxy, o IP da conexão é o do proxy e todo mundo dividiria o mesmo limite.
            // X-Forwarded-For só vale se vier de uma rede listada; senão, bastaria inventar o cabeçalho.
            var proxies = configuracao.GetSection("Proxy:RedesConfiaveis").Get<string[]>() ?? Array.Empty<string>();
            builder.Services.Configure<ForwardedHeadersOptions>(options =>
            {
                options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
                foreach (var rede in proxies.Select(System.Net.IPNetwork.Parse))
                    options.KnownNetworks.Add(new Microsoft.AspNetCore.HttpOverrides.IPNetwork(rede.BaseAddress, rede.PrefixLength));
            });

            // Limite de requisições por IP
            var loginPorMinuto = configuracao.GetValue("RateLimit:LoginPorMinuto", 5);
            var escritasPorMinuto = configuracao.GetValue("RateLimit:EscritasPorMinuto", 30);
            var requisicoesPorMinuto = configuracao.GetValue("RateLimit:RequisicoesPorMinuto", 300);
            builder.Services.AddRateLimiter(options =>
            {
                // Teto geral, que cobre também a leitura aberta. Login e escrita têm limites menores.
                options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(contexto =>
                    contexto.Request.Path.StartsWithSegments("/health")
                        ? RateLimitPartition.GetNoLimiter("health")
                        : PorIp(contexto, requisicoesPorMinuto));
                options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
                options.OnRejected = async (contexto, _) =>
                {
                    if (contexto.Lease.TryGetMetadata(MetadataName.RetryAfter, out var espera))
                        contexto.HttpContext.Response.Headers.RetryAfter = ((int)espera.TotalSeconds).ToString();

                    await EscreverProblema(contexto.HttpContext, StatusCodes.Status429TooManyRequests,
                        "Muitas requisições em pouco tempo. Aguarde um minuto e tente de novo.");
                };
                options.AddPolicy(PoliticaLogin, contexto => PorIp(contexto, loginPorMinuto));
                options.AddPolicy(PoliticaEscrita, contexto => PorIp(contexto, escritasPorMinuto));
            });

            // Tamanho máximo do corpo também no Kestrel (cobre corpo sem Content-Length)
            builder.WebHost.ConfigureKestrel(kestrel =>
            {
                kestrel.Limits.MaxRequestBodySize = LimiteDoCorpo;
                kestrel.AddServerHeader = false;
            });

            return builder;
        }

        // Fica antes de tudo no pipeline, para valer também nas respostas de erro.
        public static WebApplication UsarCabecalhosELimites(this WebApplication app)
        {
            app.Use(async (contexto, proximo) =>
            {
                var cabecalhos = contexto.Response.Headers;
                cabecalhos.XContentTypeOptions = "nosniff";
                cabecalhos.XFrameOptions = "DENY";
                cabecalhos["Referrer-Policy"] = "no-referrer";
                cabecalhos.CacheControl = "no-store";
                // A API só devolve JSON, então nada nela precisa carregar script, estilo ou frame.
                // O Swagger (só em desenvolvimento) fica de fora porque é uma página HTML.
                if (!contexto.Request.Path.StartsWithSegments("/swagger"))
                    cabecalhos.ContentSecurityPolicy = "default-src 'none'; frame-ancestors 'none'";

                if (contexto.Request.ContentLength > LimiteDoCorpo)
                {
                    contexto.Response.StatusCode = StatusCodes.Status413PayloadTooLarge;
                    await EscreverProblema(contexto, StatusCodes.Status413PayloadTooLarge,
                        $"O corpo da requisição passa do limite de {LimiteDoCorpo / 1024} KB.");
                    return;
                }

                try
                {
                    await proximo();
                }
                catch (BadHttpRequestException ex) when (ex.StatusCode == StatusCodes.Status413PayloadTooLarge && !contexto.Response.HasStarted)
                {
                    contexto.Response.StatusCode = StatusCodes.Status413PayloadTooLarge;
                    await EscreverProblema(contexto, StatusCodes.Status413PayloadTooLarge,
                        $"O corpo da requisição passa do limite de {LimiteDoCorpo / 1024} KB.");
                }
            });

            return app;
        }

        private static RateLimitPartition<string> PorIp(HttpContext contexto, int limitePorMinuto) =>
            RateLimitPartition.GetFixedWindowLimiter(
                contexto.Connection.RemoteIpAddress?.ToString() ?? "desconhecido",
                _ => new FixedWindowRateLimiterOptions
                {
                    PermitLimit = limitePorMinuto,
                    Window = TimeSpan.FromMinutes(1),
                    QueueLimit = 0
                });

        private static Task EscreverProblema(HttpContext contexto, int status, string titulo) =>
            contexto.RequestServices.GetRequiredService<IProblemDetailsService>().WriteAsync(new ProblemDetailsContext
            {
                HttpContext = contexto,
                ProblemDetails = new ProblemDetails { Status = status, Title = titulo }
            }).AsTask();
    }
}
