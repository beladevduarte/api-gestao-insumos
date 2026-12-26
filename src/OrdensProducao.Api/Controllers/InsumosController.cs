using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using OrdensProducao.Api.Dtos;
using OrdensProducao.Api.Seguranca;
using OrdensProducao.Api.Servicos;

namespace OrdensProducao.Api.Controllers
{
    // Leitura é aberta; cadastrar, editar e excluir exigem token e têm limite por IP.
    [Route("api/[controller]")]
    public class InsumosController : ApiControllerBase
    {
        private readonly InsumoService _servico;
        private readonly ILogger<InsumosController> _logger;

        public InsumosController(InsumoService servico, ILogger<InsumosController> logger)
        {
            _servico = servico;
            _logger = logger;
        }

        // GET: api/insumos?busca=far&pagina=1&tamanho=10
        [HttpGet]
        public async Task<ActionResult<PaginaResponse<InsumoResponse>>> Get(
            [FromQuery] string? busca,
            [FromQuery] int pagina = 1,
            [FromQuery] int tamanho = Paginacao.TamanhoPadrao,
            CancellationToken ct = default)
        {
            return Ok(await _servico.ListarAsync(busca, pagina, tamanho, ct));
        }

        // GET: api/insumos/5
        [HttpGet("{id:int}")]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<ActionResult<InsumoResponse>> GetById(int id, CancellationToken ct)
        {
            var resultado = await _servico.ObterAsync(id, ct);
            if (!resultado.Sucesso)
                return Falha(resultado);

            DefinirETag(resultado.Valor!.Versao);
            return Ok(resultado.Valor);
        }

        // POST: api/insumos
        [HttpPost]
        [Authorize]
        [EnableRateLimiting(ConfiguracaoSeguranca.PoliticaEscrita)]
        [ProducesResponseType(StatusCodes.Status201Created)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status409Conflict)]
        public async Task<ActionResult<InsumoResponse>> Post(InsumoRequest request, CancellationToken ct)
        {
            var resultado = await _servico.CriarAsync(request, ct);
            if (!resultado.Sucesso)
                return Falha(resultado);

            var insumo = resultado.Valor!;
            _logger.LogInformation("Insumo {Id} criado por {Usuario}", insumo.Id, User.Identity?.Name);
            DefinirETag(insumo.Versao);
            return CreatedAtAction(nameof(GetById), new { id = insumo.Id }, insumo);
        }

        // PUT: api/insumos/5
        // If-Match (opcional) com o ETag lido: se outra pessoa alterou antes, responde 412 e não grava.
        [HttpPut("{id:int}")]
        [Authorize]
        [EnableRateLimiting(ConfiguracaoSeguranca.PoliticaEscrita)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status409Conflict)]
        [ProducesResponseType(StatusCodes.Status412PreconditionFailed)]
        public async Task<ActionResult<InsumoResponse>> Put(int id, InsumoRequest request, CancellationToken ct)
        {
            var resultado = await _servico.AtualizarAsync(id, request, VersaoDoIfMatch(), ct);
            if (!resultado.Sucesso)
                return Falha(resultado);

            _logger.LogInformation("Insumo {Id} alterado por {Usuario}", id, User.Identity?.Name);
            DefinirETag(resultado.Valor!.Versao);
            return Ok(resultado.Valor);
        }

        // DELETE: api/insumos/5
        [HttpDelete("{id:int}")]
        [Authorize]
        [EnableRateLimiting(ConfiguracaoSeguranca.PoliticaEscrita)]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status412PreconditionFailed)]
        public async Task<IActionResult> Delete(int id, CancellationToken ct)
        {
            var resultado = await _servico.ExcluirAsync(id, VersaoDoIfMatch(), ct);
            if (!resultado.Sucesso)
                return Falha(resultado);

            _logger.LogInformation("Insumo {Id} excluído por {Usuario}", id, User.Identity?.Name);
            return NoContent();
        }
    }
}
