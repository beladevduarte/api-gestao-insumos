using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using OrdensProducao.Api.Data;
using OrdensProducao.Api.Dtos;
using OrdensProducao.Api.Models;
using OrdensProducao.Api.Seguranca;
using OrdensProducao.Api.Servicos;

namespace OrdensProducao.Api.Controllers
{
    [Route("api/[controller]")]
    public class OrdemProducaoController : ApiControllerBase
    {
        private readonly AppDbContext _context;

        public OrdemProducaoController(AppDbContext context)
        {
            _context = context;
        }

        [HttpGet]
        public async Task<ActionResult<IReadOnlyList<OrdemProducaoResponse>>> ListarOrdens()
        {
            // Include carrega os itens na mesma consulta, em vez de uma consulta por ordem.
            var ordens = await _context.Ordens
                .AsNoTracking()
                .Include(o => o.Itens)
                .OrderBy(o => o.Id)
                .ToListAsync();

            return Ok(ordens.Select(ParaResponse).ToList());
        }

        [HttpGet("{id:int}")]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<ActionResult<OrdemProducaoResponse>> ObterOrdem(int id)
        {
            var ordem = await _context.Ordens.AsNoTracking().Include(o => o.Itens).FirstOrDefaultAsync(o => o.Id == id);
            return ordem is null ? OrdemNaoEncontrada() : Ok(ParaResponse(ordem));
        }

        [HttpPost]
        [Authorize]
        [EnableRateLimiting(ConfiguracaoSeguranca.PoliticaEscrita)]
        [ProducesResponseType(StatusCodes.Status201Created)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        public async Task<ActionResult<OrdemProducaoResponse>> CriarOrdem([FromBody] CriarOrdemRequest request)
        {
            var erros = OrdemProducaoValidador.Validar(request);
            if (erros.Count > 0)
                return ValidationProblem(new ValidationProblemDetails(erros) { Title = "Dados inválidos.", Status = 400 });

            var ordem = new OrdemProducao
            {
                Descricao = request.Descricao!.Trim(),
                Status = StatusOrdem.Pendente,
                Itens = (request.Itens ?? new()).Select(i => new ItemReceita
                {
                    NomeInsumo = i.NomeInsumo!.Trim(),
                    Quantidade = i.Quantidade!.Value
                }).ToList()
            };

            _context.Ordens.Add(ordem);
            await _context.SaveChangesAsync();

            return CreatedAtAction(nameof(ObterOrdem), new { id = ordem.Id }, ParaResponse(ordem));
        }

        [HttpPut("{id:int}/cancelar")]
        [Authorize]
        [EnableRateLimiting(ConfiguracaoSeguranca.PoliticaEscrita)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status409Conflict)]
        public async Task<ActionResult<OrdemProducaoResponse>> CancelarOrdem(int id)
        {
            var ordem = await _context.Ordens.Include(o => o.Itens).FirstOrDefaultAsync(o => o.Id == id);
            if (ordem is null)
                return OrdemNaoEncontrada();

            if (ordem.Status == StatusOrdem.Cancelada)
                return Problem(statusCode: StatusCodes.Status409Conflict, title: "Conflito.",
                    detail: "A ordem de produção já está cancelada.");

            ordem.Status = StatusOrdem.Cancelada;
            await _context.SaveChangesAsync();
            return Ok(ParaResponse(ordem));
        }

        private ObjectResult OrdemNaoEncontrada() =>
            Problem(statusCode: StatusCodes.Status404NotFound, title: "Não encontrado.",
                detail: "Ordem de produção não encontrada.");

        private static OrdemProducaoResponse ParaResponse(OrdemProducao o) => new(
            o.Id, o.Descricao, o.Status,
            o.Itens.Select(i => new ItemReceitaResponse(i.Id, i.NomeInsumo, i.Quantidade)).ToList());
    }
}
