using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.OpenApi.Models;
using OrdensProducao.Api.Data;
using OrdensProducao.Api.Operacao;
using OrdensProducao.Api.Repositorios;
using OrdensProducao.Api.Seguranca;
using OrdensProducao.Api.Servicos;

// Gera o hash da senha do usuário sem subir a API. A senha é lida da entrada padrão,
// para não ficar no histórico do terminal.
if (args.Length > 0 && args[0] == "--gerar-hash-senha")
{
    Console.Error.Write("Senha: ");
    var senha = Console.ReadLine() ?? string.Empty;
    if (senha.Length < 8)
    {
        Console.Error.WriteLine("A senha precisa ter pelo menos 8 caracteres.");
        return 1;
    }
    Console.WriteLine(LoginService.GerarHash(senha));
    return 0;
}

var builder = WebApplication.CreateBuilder(args);

// "--aplicar-migrations" atualiza o banco e sai. Com mais de uma instância da API, é um passo
// do deploy, e a subida fica com Database__AplicarMigrationsAoIniciar=false.
var soMigrations = args.Contains("--aplicar-migrations");

// Services
builder.Services.AddProblemDetails(options => options.CustomizeProblemDetails = contexto =>
{
    // Erros gerados pelo framework, e não pelas regras, viriam com o título em inglês.
    var problema = contexto.ProblemDetails;
    problema.Title = (problema.Status, problema.Title) switch
    {
        (StatusCodes.Status404NotFound, "Not Found") => "Endereço não encontrado.",
        (StatusCodes.Status405MethodNotAllowed, "Method Not Allowed") => "Método não aceito neste endereço.",
        (StatusCodes.Status415UnsupportedMediaType, "Unsupported Media Type") => "Envie o corpo em JSON (Content-Type: application/json).",
        (StatusCodes.Status500InternalServerError, _) => "Erro inesperado. Tente de novo em instantes.",
        _ => problema.Title
    };
});
builder.Services.AddControllers()
    .ConfigureApiBehaviorOptions(options =>
    {
        // Erros de leitura do JSON (tipo errado, corpo vazio) também em português.
        options.InvalidModelStateResponseFactory = context =>
        {
            var campos = context.ModelState
                .Where(e => e.Value?.Errors.Count > 0)
                .Select(e => NomeDoCampo(e.Key))
                .Distinct()
                .ToList();

            // Se algum campo específico falhou, o erro genérico do corpo só polui a resposta.
            if (campos.Count > 1)
                campos.Remove("body");

            var erros = campos.ToDictionary(
                campo => campo,
                campo => new[] { campo == "body"
                    ? "O corpo da requisição é obrigatório e deve ser um JSON válido."
                    : "Valor em formato inválido." });

            return new BadRequestObjectResult(new ValidationProblemDetails(erros)
            {
                Title = "Dados inválidos.",
                Status = StatusCodes.Status400BadRequest
            });
        };
    });
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(swagger =>
{
    // Botão "Authorize" no Swagger para colar o token do login
    var esquema = new OpenApiSecurityScheme
    {
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        Description = "Token obtido em POST /api/auth/login",
        Reference = new OpenApiReference { Type = ReferenceType.SecurityScheme, Id = "Bearer" }
    };
    swagger.AddSecurityDefinition("Bearer", esquema);
    swagger.AddSecurityRequirement(new OpenApiSecurityRequirement { { esquema, Array.Empty<string>() } });
});

// JWT, CORS, limite de requisições e tamanho do corpo (Seguranca/ConfiguracaoSeguranca.cs)
builder.AdicionarSeguranca();

// Verificações de saúde, rastreamento e métricas (Operacao/ConfiguracaoOperacao.cs)
builder.AdicionarOperacao();

// DbContext
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");
if (string.IsNullOrWhiteSpace(connectionString))
    throw new InvalidOperationException(
        "Connection string 'DefaultConnection' não configurada. Defina ConnectionStrings__DefaultConnection.");

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlServer(connectionString, sql => sql.EnableRetryOnFailure()));

builder.Services.AddScoped<IInsumoRepository, InsumoRepository>();
builder.Services.AddScoped<InsumoService>();
builder.Services.AddScoped<IOrdemProducaoRepository, OrdemProducaoRepository>();
builder.Services.AddScoped<OrdemProducaoService>();

var app = builder.Build();

// Vem primeiro: daqui em diante o IP e o protocolo são os do cliente, não os do proxy.
app.UseForwardedHeaders();

// Fora de desenvolvimento, erro inesperado vira um 500 genérico em ProblemDetails:
// o detalhe vai para o log, nunca para a resposta.
if (!app.Environment.IsDevelopment())
    app.UseExceptionHandler();

app.UsarCabecalhosELimites();
// Rota inexistente (404) e método não aceito (405) também respondem em ProblemDetails.
app.UseStatusCodePages();

// Cria o banco e aplica as migrations pendentes ao subir
if (soMigrations || app.Configuration.GetValue("Database:AplicarMigrationsAoIniciar", true))
{
    using var scope = app.Services.CreateScope();
    scope.ServiceProvider.GetRequiredService<AppDbContext>().Database.Migrate();
}

if (soMigrations)
    return 0;

// Pipeline
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseCors(ConfiguracaoSeguranca.PoliticaCors);

app.UseHttpsRedirection();
// O limite vem antes da autenticação, para contar também as tentativas sem token.
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();
app.MapearSaude();

app.Run();
return 0;

// "$.custo" -> "custo"; "", "$" ou "request" -> "body"
static string NomeDoCampo(string chave)
{
    if (string.IsNullOrEmpty(chave) || chave == "$" || chave == "request")
        return "body";

    var campo = chave.StartsWith("$.") ? chave[2..] : chave;
    return char.ToLowerInvariant(campo[0]) + campo[1..];
}

// Permite que os testes de integração usem WebApplicationFactory<Program>.
public partial class Program { }