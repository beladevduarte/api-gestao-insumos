using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ZCK.OrdensProducao.Api.Data;
using ZCK.OrdensProducao.Api.Repositorios;
using ZCK.OrdensProducao.Api.Servicos;

var builder = WebApplication.CreateBuilder(args);

// Services
builder.Services.AddProblemDetails();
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
builder.Services.AddSwaggerGen();

// CORS
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAll", policy =>
    {
        policy.AllowAnyOrigin()
              .AllowAnyMethod()
              .AllowAnyHeader();
    });
});

// DbContext
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");
if (string.IsNullOrWhiteSpace(connectionString))
    throw new InvalidOperationException(
        "Connection string 'DefaultConnection' não configurada. Defina ConnectionStrings__DefaultConnection.");

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlServer(connectionString, sql => sql.EnableRetryOnFailure()));

builder.Services.AddScoped<IInsumoRepository, InsumoRepository>();
builder.Services.AddScoped<InsumoService>();

var app = builder.Build();

// Cria o banco e aplica as migrations pendentes ao subir
if (app.Configuration.GetValue("Database:AplicarMigrationsAoIniciar", true))
{
    using var scope = app.Services.CreateScope();
    scope.ServiceProvider.GetRequiredService<AppDbContext>().Database.Migrate();
}

// Pipeline
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseCors("AllowAll");

app.UseHttpsRedirection();
app.UseAuthorization();

app.MapControllers();

app.Run();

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