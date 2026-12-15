using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using OrdensProducao.Api.Dtos;

namespace OrdensProducao.Api.Seguranca
{
    public class LoginService
    {
        private static readonly PasswordHasher<object> Hasher = new();
        private readonly AuthOptions _opcoes;
        private readonly TimeProvider _relogio;

        public LoginService(IOptions<AuthOptions> opcoes, TimeProvider relogio)
        {
            _opcoes = opcoes.Value;
            _relogio = relogio;
        }

        public static string GerarHash(string senha) => Hasher.HashPassword(new object(), senha);

        // Devolve null quando usuário ou senha não conferem, sem dizer qual dos dois errou.
        public LoginResponse? Entrar(LoginRequest? request)
        {
            var usuario = request?.Usuario ?? string.Empty;
            var senha = request?.Senha ?? string.Empty;

            var usuarioConfere = CryptographicOperations.FixedTimeEquals(
                Encoding.UTF8.GetBytes(usuario), Encoding.UTF8.GetBytes(_opcoes.Usuario));

            // A senha é verificada mesmo com usuário errado, para o tempo de resposta
            // não revelar se o usuário existe.
            var senhaConfere = senha.Length > 0 &&
                Hasher.VerifyHashedPassword(new object(), _opcoes.SenhaHash, senha) != PasswordVerificationResult.Failed;

            if (!usuarioConfere || !senhaConfere)
                return null;

            var agora = _relogio.GetUtcNow();
            var expiraEm = agora.AddMinutes(_opcoes.MinutosDeValidade);

            var token = new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
            {
                Subject = new ClaimsIdentity(new[] { new Claim(JwtRegisteredClaimNames.Sub, _opcoes.Usuario) }),
                Issuer = _opcoes.Emissor,
                Audience = _opcoes.Publico,
                IssuedAt = agora.UtcDateTime,
                NotBefore = agora.UtcDateTime,
                Expires = expiraEm.UtcDateTime,
                SigningCredentials = new SigningCredentials(
                    new SymmetricSecurityKey(_opcoes.ChaveEmBytes()), SecurityAlgorithms.HmacSha256)
            });

            return new LoginResponse(token, expiraEm, _opcoes.Usuario);
        }
    }
}
