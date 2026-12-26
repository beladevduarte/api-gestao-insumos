using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using OrdensProducao.Api.Dtos;
using OrdensProducao.Api.Seguranca;
using OrdensProducao.Api.Servicos;

namespace OrdensProducao.Api.Controllers
{
    [Route("api/[controller]")]
    public class OrdemProducaoController : ApiControllerBase
    {
        private readonly OrdemProducaoService _servico;
        private readonly ILogger<OrdemProducaoController> _logger;

        public OrdemProducaoController(OrdemProducaoService servico, ILogger<OrdemProducaoController> logger)
        {
            _servico = servico;
            _logger = logger;
        }

        // GET: api/ordemproducao?pagina=1&tamanho=10
        [HttpGet]
        public async Task<ActionResult<PaginaResponse<OrdemProducaoResponse>>> ListarOrdens(
            [FromQuery] int pagina = 1,
            [FromQuery] int tamanho = Paginacao.TamanhoPadrao,
            CancellationToken ct = default)
        {
            return Ok(await _servico.ListarAsync(pagina, tamanho, ct));
        }

        [HttpGet("{id:int}")]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<ActionResult<OrdemProducaoResponse>> ObterOrdem(int id, CancellationToken ct)
        {
            var resultado = await _servico.ObterAsync(id, ct);
            return resultado.Sucesso ? Ok(resultado.Valor) : Falha(resultado);
        }

        [HttpPost]
        [Authorize]
        [EnableRateLimiting(ConfiguracaoSeguranca.PoliticaEscrita)]
        [ProducesResponseType(StatusCodes.Status201Created)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        public async Task<ActionResult<OrdemProducaoResponse>> CriarOrdem(
            [FromBody] CriarOrdemRequest request, CancellationToken ct)
        {
            var resultado = await _servico.CriarAsync(request, ct);
            if (!resultado.Sucesso)
                return Falha(resultado);

            var ordem = resultado.Valor!;
            _logger.LogInformation("Ordem {Id} criada por {Usuario}", ordem.Id, User.Identity?.Name);
            return CreatedAtAction(nameof(ObterOrdem), new { id = ordem.Id }, ordem);
        }

        [HttpPut("{id:int}/cancelar")]
        [Authorize]
        [EnableRateLimiting(ConfiguracaoSeguranca.PoliticaEscrita)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status409Conflict)]
        public async Task<ActionResult<OrdemProducaoResponse>> CancelarOrdem(int id, CancellationToken ct)
        {
            var resultado = await _servico.CancelarAsync(id, ct);
            if (!resultado.Sucesso)
                return Falha(resultado);

            _logger.LogInformation("Ordem {Id} cancelada por {Usuario}", id, User.Identity?.Name);
            return Ok(resultado.Valor);
        }
    }
}
