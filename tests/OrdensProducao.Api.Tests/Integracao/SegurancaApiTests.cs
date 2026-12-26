using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using OrdensProducao.Api.Models;
using OrdensProducao.Api.Repositorios;

namespace OrdensProducao.Api.Tests.Integracao
{
    public class SegurancaApiTests : IDisposable
    {
        private readonly ApiFactory _factory = new();
        private readonly HttpClient _anonimo;

        public SegurancaApiTests()
        {
            _factory.CriarBanco();
            _anonimo = _factory.CreateClient();
        }

        public void Dispose() => _factory.Dispose();

        private static StringContent Json(object corpo) =>
            new(JsonSerializer.Serialize(corpo), Encoding.UTF8, "application/json");

        private static readonly object InsumoValido = new { nome = "Farinha", unidadeMedida = "Kg", custo = 1m };

        // --- Autenticação ---

        public static IEnumerable<object[]> RotasDeEscrita() => new[]
        {
            new object[] { "POST", "/api/insumos" },
            new object[] { "PUT", "/api/insumos/1" },
            new object[] { "DELETE", "/api/insumos/1" },
            new object[] { "POST", "/api/ordemproducao" },
            new object[] { "PUT", "/api/ordemproducao/1/cancelar" },
        };

        [Theory]
        [MemberData(nameof(RotasDeEscrita))]
        public async Task Escrita_sem_token_e_401_em_problem_json(string metodo, string rota)
        {
            var requisicao = new HttpRequestMessage(new HttpMethod(metodo), rota) { Content = Json(InsumoValido) };

            var resposta = await _anonimo.SendAsync(requisicao);

            Assert.Equal(HttpStatusCode.Unauthorized, resposta.StatusCode);
            Assert.Equal("application/problem+json", resposta.Content.Headers.ContentType?.MediaType);
        }

        [Theory]
        [InlineData("/api/insumos")]
        [InlineData("/api/ordemproducao")]
        public async Task Leitura_continua_aberta(string rota)
        {
            Assert.Equal(HttpStatusCode.OK, (await _anonimo.GetAsync(rota)).StatusCode);
        }

        [Fact]
        public async Task Login_correto_devolve_token_que_libera_a_escrita()
        {
            var login = await _anonimo.PostAsJsonAsync("/api/auth/login", new { usuario = ApiFactory.Usuario, senha = ApiFactory.Senha });
            Assert.Equal(HttpStatusCode.OK, login.StatusCode);
            var token = (await login.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("token").GetString();

            var requisicao = new HttpRequestMessage(HttpMethod.Post, "/api/insumos") { Content = Json(InsumoValido) };
            requisicao.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

            Assert.Equal(HttpStatusCode.Created, (await _anonimo.SendAsync(requisicao)).StatusCode);
        }

        [Theory]
        [InlineData(ApiFactory.Usuario, "senha-errada")]
        [InlineData("outro", ApiFactory.Senha)]
        [InlineData("", "")]
        public async Task Login_errado_e_401_sem_dizer_o_que_errou(string usuario, string senha)
        {
            var resposta = await _anonimo.PostAsJsonAsync("/api/auth/login", new { usuario, senha });

            Assert.Equal(HttpStatusCode.Unauthorized, resposta.StatusCode);
            var corpo = await resposta.Content.ReadFromJsonAsync<JsonElement>();
            Assert.Equal("Usuário ou senha inválidos.", corpo.GetProperty("title").GetString());
        }

        private static string Base64Url(string texto) =>
            Convert.ToBase64String(Encoding.UTF8.GetBytes(texto)).TrimEnd('=').Replace('+', '-').Replace('/', '_');

        private static string Token(string chave, DateTime expira, string emissor = "ordens-producao-api") =>
            new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
            {
                Subject = new ClaimsIdentity(new[] { new Claim("sub", ApiFactory.Usuario) }),
                Issuer = emissor,
                Audience = "ordens-producao-front",
                NotBefore = expira.AddHours(-2),
                IssuedAt = expira.AddHours(-2),
                Expires = expira,
                SigningCredentials = new SigningCredentials(
                    new SymmetricSecurityKey(Encoding.UTF8.GetBytes(chave)), SecurityAlgorithms.HmacSha256)
            });

        public static IEnumerable<object[]> TokensInvalidos()
        {
            var exp = DateTimeOffset.UtcNow.AddHours(1).ToUnixTimeSeconds();
            yield return new object[] { "alg none", $"{Base64Url("{\"alg\":\"none\",\"typ\":\"JWT\"}")}.{Base64Url($"{{\"sub\":\"teste\",\"exp\":{exp}}}")}." };
            yield return new object[] { "outra chave", Token("uma-chave-diferente-com-mais-de-32-caracteres", DateTime.UtcNow.AddHours(1)) };
            yield return new object[] { "expirado", Token(ApiFactory.ChaveJwt, DateTime.UtcNow.AddMinutes(-5)) };
            yield return new object[] { "outro emissor", Token(ApiFactory.ChaveJwt, DateTime.UtcNow.AddHours(1), emissor: "outro-sistema") };
            yield return new object[] { "lixo", "nao.e.um-token" };
        }

        [Theory]
        [MemberData(nameof(TokensInvalidos))]
        public async Task Token_invalido_e_401(string caso, string token)
        {
            var requisicao = new HttpRequestMessage(HttpMethod.Post, "/api/insumos") { Content = Json(InsumoValido) };
            requisicao.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

            var resposta = await _anonimo.SendAsync(requisicao);

            Assert.True(resposta.StatusCode == HttpStatusCode.Unauthorized, $"{caso}: veio {(int)resposta.StatusCode}");
        }

        [Fact]
        public async Task Token_valido_assinado_com_a_chave_certa_e_aceito()
        {
            // Garante que o teste acima falha pelo motivo certo, e não por um token mal montado.
            var requisicao = new HttpRequestMessage(HttpMethod.Post, "/api/insumos") { Content = Json(InsumoValido) };
            requisicao.Headers.Authorization = new AuthenticationHeaderValue("Bearer", Token(ApiFactory.ChaveJwt, DateTime.UtcNow.AddHours(1)));

            Assert.Equal(HttpStatusCode.Created, (await _anonimo.SendAsync(requisicao)).StatusCode);
        }

        // --- Limites ---

        [Fact]
        public async Task Login_bloqueia_com_429_depois_do_limite()
        {
            using var factory = new ApiFactory(("RateLimit:LoginPorMinuto", "3"));
            var cliente = factory.CreateClient();

            var codigos = new List<HttpStatusCode>();
            for (var i = 0; i < 4; i++)
                codigos.Add((await cliente.PostAsJsonAsync("/api/auth/login", new { usuario = "x", senha = "y" })).StatusCode);

            Assert.Equal(new[] { HttpStatusCode.Unauthorized, HttpStatusCode.Unauthorized, HttpStatusCode.Unauthorized, HttpStatusCode.TooManyRequests }, codigos);

            // Nem a senha certa passa enquanto o bloqueio durar.
            var certa = await cliente.PostAsJsonAsync("/api/auth/login", new { usuario = ApiFactory.Usuario, senha = ApiFactory.Senha });
            Assert.Equal(HttpStatusCode.TooManyRequests, certa.StatusCode);
            Assert.True(certa.Headers.Contains("Retry-After"));
        }

        [Fact]
        public async Task Escrita_bloqueia_com_429_depois_do_limite()
        {
            using var factory = new ApiFactory(("RateLimit:EscritasPorMinuto", "2"));
            factory.CriarBanco();
            var cliente = factory.CriarClienteAutenticado();

            var codigos = new List<HttpStatusCode>();
            for (var i = 0; i < 3; i++)
                codigos.Add((await cliente.PostAsJsonAsync("/api/insumos", new { nome = $"Insumo {i}", unidadeMedida = "Kg", custo = 1m })).StatusCode);

            Assert.Equal(new[] { HttpStatusCode.Created, HttpStatusCode.Created, HttpStatusCode.TooManyRequests }, codigos);
            // A leitura não entra no limite.
            Assert.Equal(HttpStatusCode.OK, (await cliente.GetAsync("/api/insumos")).StatusCode);
        }

        [Fact]
        public async Task Corpo_acima_de_64_KB_e_413()
        {
            var cliente = _factory.CriarClienteAutenticado();
            var corpo = Json(new { nome = new string('a', 70 * 1024), unidadeMedida = "Kg", custo = 1m });

            var resposta = await cliente.PostAsync("/api/insumos", corpo);

            Assert.Equal(HttpStatusCode.RequestEntityTooLarge, resposta.StatusCode);
        }

        // --- CORS e cabeçalhos ---

        private async Task<HttpResponseMessage> Preflight(string origem)
        {
            var requisicao = new HttpRequestMessage(HttpMethod.Options, "/api/insumos");
            requisicao.Headers.Add("Origin", origem);
            requisicao.Headers.Add("Access-Control-Request-Method", "POST");
            return await _anonimo.SendAsync(requisicao);
        }

        [Fact]
        public async Task Cors_libera_so_a_origem_do_front()
        {
            var front = await Preflight("http://localhost:4200");
            var outro = await Preflight("http://site-malicioso.example");

            Assert.Equal("http://localhost:4200", Assert.Single(front.Headers.GetValues("Access-Control-Allow-Origin")));
            Assert.False(outro.Headers.Contains("Access-Control-Allow-Origin"));
        }

        [Fact]
        public async Task Respostas_tem_cabecalhos_de_seguranca()
        {
            var resposta = await _anonimo.GetAsync("/api/insumos");

            Assert.Equal("nosniff", resposta.Headers.GetValues("X-Content-Type-Options").Single());
            Assert.Equal("DENY", resposta.Headers.GetValues("X-Frame-Options").Single());
            Assert.Contains("default-src 'none'", resposta.Headers.GetValues("Content-Security-Policy").Single());
        }

        // --- Erros ---

        [Fact]
        public async Task Erro_inesperado_vira_500_generico_sem_detalhes_internos()
        {
            using var factory = new ApiFactory
            {
                TrocarServicos = services =>
                {
                    services.RemoveAll<IInsumoRepository>();
                    services.AddScoped<IInsumoRepository, RepositorioQueFalha>();
                }
            };
            factory.CriarBanco();

            var resposta = await factory.CreateClient().GetAsync("/api/insumos");
            var corpo = await resposta.Content.ReadAsStringAsync();

            Assert.Equal(HttpStatusCode.InternalServerError, resposta.StatusCode);
            Assert.Equal("application/problem+json", resposta.Content.Headers.ContentType?.MediaType);
            Assert.DoesNotContain("detalhe-interno", corpo);
            Assert.DoesNotContain("RepositorioQueFalha", corpo);
        }

        private class RepositorioQueFalha : IInsumoRepository
        {
            private static Exception Erro() => new InvalidOperationException("detalhe-interno: senha do banco");
            public Task<(List<Insumo> Itens, int Total)> BuscarAsync(string? busca, int pular, int pegar, CancellationToken ct = default) => throw Erro();
            public Task<Insumo?> ObterAsync(int id, CancellationToken ct = default) => throw Erro();
            public Task<bool> ExisteNomeAsync(string nome, int? ignorarId = null, CancellationToken ct = default) => throw Erro();
            public void Adicionar(Insumo insumo) => throw Erro();
            public void Remover(Insumo insumo) => throw Erro();
            public Task SalvarAsync(CancellationToken ct = default) => throw Erro();
        }
    }
}
