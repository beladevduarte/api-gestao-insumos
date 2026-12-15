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

        public InsumosController(InsumoService servico)
        {
            _servico = servico;
        }

        // GET: api/insumos?busca=far&pagina=1&tamanho=10
        [HttpGet]
        public async Task<ActionResult<PaginaResponse<InsumoResponse>>> Get(
            [FromQuery] string? busca,
            [FromQuery] int pagina = 1,
            [FromQuery] int tamanho = InsumoService.TamanhoPadrao)
        {
            return Ok(await _servico.ListarAsync(busca, pagina, tamanho));
        }

        // GET: api/insumos/5
        [HttpGet("{id:int}")]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<ActionResult<InsumoResponse>> GetById(int id)
        {
            var resultado = await _servico.ObterAsync(id);
            return resultado.Sucesso ? Ok(resultado.Valor) : Falha(resultado);
        }

        // POST: api/insumos
        [HttpPost]
        [Authorize]
        [EnableRateLimiting(ConfiguracaoSeguranca.PoliticaEscrita)]
        [ProducesResponseType(StatusCodes.Status201Created)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status409Conflict)]
        public async Task<ActionResult<InsumoResponse>> Post(InsumoRequest request)
        {
            var resultado = await _servico.CriarAsync(request);
            if (!resultado.Sucesso)
                return Falha(resultado);

            return CreatedAtAction(nameof(GetById), new { id = resultado.Valor!.Id }, resultado.Valor);
        }

        // PUT: api/insumos/5
        [HttpPut("{id:int}")]
        [Authorize]
        [EnableRateLimiting(ConfiguracaoSeguranca.PoliticaEscrita)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status409Conflict)]
        public async Task<ActionResult<InsumoResponse>> Put(int id, InsumoRequest request)
        {
            var resultado = await _servico.AtualizarAsync(id, request);
            return resultado.Sucesso ? Ok(resultado.Valor) : Falha(resultado);
        }

        // DELETE: api/insumos/5
        [HttpDelete("{id:int}")]
        [Authorize]
        [EnableRateLimiting(ConfiguracaoSeguranca.PoliticaEscrita)]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> Delete(int id)
        {
            var resultado = await _servico.ExcluirAsync(id);
            return resultado.Sucesso ? NoContent() : Falha(resultado);
        }
    }
}
