using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using OrdensProducao.Api.Dtos;
using OrdensProducao.Api.Seguranca;

namespace OrdensProducao.Api.Controllers
{
    [Route("api/auth")]
    public class AuthController : ApiControllerBase
    {
        private readonly LoginService _login;
        private readonly ILogger<AuthController> _logger;

        public AuthController(LoginService login, ILogger<AuthController> logger)
        {
            _login = login;
            _logger = logger;
        }

        // POST: api/auth/login
        [HttpPost("login")]
        [AllowAnonymous]
        [EnableRateLimiting(ConfiguracaoSeguranca.PoliticaLogin)]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status429TooManyRequests)]
        public ActionResult<LoginResponse> Login(LoginRequest? request)
        {
            var resposta = _login.Entrar(request);
            if (resposta is null)
            {
                _logger.LogWarning("Login recusado para o IP {Ip}", HttpContext.Connection.RemoteIpAddress);
                return Problem(title: "Usuário ou senha inválidos.", statusCode: StatusCodes.Status401Unauthorized);
            }

            return Ok(resposta);
        }
    }
}
