using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using OrdensProducao.Api.Dtos;
using OrdensProducao.Api.Seguranca;

namespace OrdensProducao.Api.Tests.Seguranca
{
    public class LoginServiceTests
    {
        private static readonly string Hash = LoginService.GerarHash("senha-correta");

        private static AuthOptions Opcoes() => new()
        {
            Usuario = "admin",
            SenhaHash = Hash,
            ChaveJwt = new string('k', 40),
            MinutosDeValidade = 30
        };

        private static LoginService Servico() => new(Options.Create(Opcoes()), TimeProvider.System);

        [Fact]
        public void Credenciais_certas_geram_token_com_validade_configurada()
        {
            var antes = DateTimeOffset.UtcNow;

            var resposta = Servico().Entrar(new LoginRequest("admin", "senha-correta"));

            Assert.NotNull(resposta);
            var token = new JsonWebToken(resposta!.Token);
            Assert.Equal("admin", token.Subject);
            Assert.Equal("HS256", token.Alg);
            Assert.InRange(resposta.ExpiraEm, antes.AddMinutes(29), antes.AddMinutes(31));
        }

        [Theory]
        [InlineData("admin", "senha-errada")]
        [InlineData("Admin", "senha-correta")]
        [InlineData("outro", "senha-correta")]
        [InlineData("admin", "")]
        [InlineData(null, null)]
        public void Credenciais_erradas_nao_geram_token(string? usuario, string? senha)
        {
            Assert.Null(Servico().Entrar(new LoginRequest(usuario, senha)));
        }

        [Fact]
        public void Corpo_nulo_nao_gera_token()
        {
            Assert.Null(Servico().Entrar(null));
        }

        [Fact]
        public void Hash_nao_contem_a_senha_e_muda_a_cada_geracao()
        {
            var primeiro = LoginService.GerarHash("minha-senha");
            var segundo = LoginService.GerarHash("minha-senha");

            Assert.DoesNotContain("minha-senha", primeiro);
            Assert.NotEqual(primeiro, segundo);
        }

        [Fact]
        public void Configuracao_completa_e_aceita()
        {
            Opcoes().Validar();
        }

        [Fact]
        public void Configuracao_sem_usuario_senha_ou_com_chave_curta_impede_a_subida()
        {
            var opcoes = new AuthOptions { ChaveJwt = "curta" };

            var erro = Assert.Throws<InvalidOperationException>(opcoes.Validar);

            Assert.Contains("Auth__Usuario", erro.Message);
            Assert.Contains("Auth__SenhaHash", erro.Message);
            Assert.Contains("Auth__ChaveJwt", erro.Message);
        }
    }
}
