using Microsoft.EntityFrameworkCore;
using OrdensProducao.Api.Data;
using OrdensProducao.Api.Models;

namespace OrdensProducao.Api.Repositorios
{
    public class InsumoRepository : IInsumoRepository
    {
        private readonly AppDbContext _context;

        public InsumoRepository(AppDbContext context)
        {
            _context = context;
        }

        public async Task<(List<Insumo> Itens, int Total)> BuscarAsync(string? busca, int pular, int pegar, CancellationToken ct = default)
        {
            var consulta = _context.Insumos.AsNoTracking();

            if (!string.IsNullOrWhiteSpace(busca))
            {
                var termo = busca.Trim().ToUpper();
                consulta = consulta.Where(i => i.Nome.ToUpper().Contains(termo));
            }

            var total = await consulta.CountAsync(ct);
            var itens = await consulta
                .OrderBy(i => i.Nome)
                .ThenBy(i => i.Id)
                .Skip(pular)
                .Take(pegar)
                .ToListAsync(ct);

            return (itens, total);
        }

        public Task<Insumo?> ObterAsync(int id, CancellationToken ct = default) =>
            _context.Insumos.FirstOrDefaultAsync(i => i.Id == id, ct);

        public Task<bool> ExisteNomeAsync(string nome, int? ignorarId = null, CancellationToken ct = default)
        {
            // ToUpper vira UPPER() no SQL, então funciona igual no SQL Server e no SQLite dos testes.
            var nomeMaiusculo = nome.ToUpper();
            return _context.Insumos.AnyAsync(i =>
                i.Nome.ToUpper() == nomeMaiusculo && (ignorarId == null || i.Id != ignorarId), ct);
        }

        public void Adicionar(Insumo insumo) => _context.Insumos.Add(insumo);

        public void Remover(Insumo insumo) => _context.Insumos.Remove(insumo);

        public async Task SalvarAsync(CancellationToken ct = default)
        {
            try
            {
                await _context.SaveChangesAsync(ct);
            }
            catch (DbUpdateException ex) when (ViolouNomeUnico(ex))
            {
                throw new NomeDuplicadoException(ex);
            }
            catch (DbUpdateConcurrencyException ex)
            {
                throw await ex.ParaConcorrenciaAsync(ct);
            }
        }

        // SQL Server cita o nome do índice; SQLite cita a coluna.
        private static bool ViolouNomeUnico(DbUpdateException ex)
        {
            var mensagem = ex.InnerException?.Message ?? string.Empty;
            return mensagem.Contains("IX_Insumos_Nome") || mensagem.Contains("Insumos.Nome");
        }
    }
}
