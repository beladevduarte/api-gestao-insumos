using Microsoft.EntityFrameworkCore;
using OrdensProducao.Api.Data;
using OrdensProducao.Api.Models;

namespace OrdensProducao.Api.Repositorios
{
    public class OrdemProducaoRepository : IOrdemProducaoRepository
    {
        private readonly AppDbContext _context;

        public OrdemProducaoRepository(AppDbContext context)
        {
            _context = context;
        }

        public async Task<(List<OrdemProducao> Ordens, int Total)> ListarAsync(
            int pular, int pegar, CancellationToken ct = default)
        {
            var total = await _context.Ordens.CountAsync(ct);

            // Include carrega os itens na mesma consulta, em vez de uma consulta por ordem.
            var ordens = await _context.Ordens
                .AsNoTracking()
                .Include(o => o.Itens)
                .OrderBy(o => o.Id)
                .Skip(pular)
                .Take(pegar)
                .ToListAsync(ct);

            return (ordens, total);
        }

        public Task<OrdemProducao?> ObterAsync(int id, CancellationToken ct = default) =>
            _context.Ordens.Include(o => o.Itens).FirstOrDefaultAsync(o => o.Id == id, ct);

        public void Adicionar(OrdemProducao ordem) => _context.Ordens.Add(ordem);

        public async Task SalvarAsync(CancellationToken ct = default)
        {
            try
            {
                await _context.SaveChangesAsync(ct);
            }
            catch (DbUpdateConcurrencyException ex)
            {
                throw await ex.ParaConcorrenciaAsync(ct);
            }
        }
    }
}
