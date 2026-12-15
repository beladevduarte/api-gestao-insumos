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

        public async Task<(List<Insumo> Itens, int Total)> BuscarAsync(string? busca, int pular, int pegar)
        {
            var consulta = _context.Insumos.AsNoTracking();

            if (!string.IsNullOrWhiteSpace(busca))
            {
                var termo = busca.Trim().ToUpper();
                consulta = consulta.Where(i => i.Nome.ToUpper().Contains(termo));
            }

            var total = await consulta.CountAsync();
            var itens = await consulta
                .OrderBy(i => i.Nome)
                .ThenBy(i => i.Id)
                .Skip(pular)
                .Take(pegar)
                .ToListAsync();

            return (itens, total);
        }

        public Task<Insumo?> ObterAsync(int id) =>
            _context.Insumos.FirstOrDefaultAsync(i => i.Id == id);

        public Task<bool> ExisteNomeAsync(string nome, int? ignorarId = null)
        {
            // ToUpper vira UPPER() no SQL, então funciona igual no SQL Server e no SQLite dos testes.
            var nomeMaiusculo = nome.ToUpper();
            return _context.Insumos.AnyAsync(i =>
                i.Nome.ToUpper() == nomeMaiusculo && (ignorarId == null || i.Id != ignorarId));
        }

        public async Task AdicionarAsync(Insumo insumo) =>
            await _context.Insumos.AddAsync(insumo);

        public Task RemoverAsync(Insumo insumo)
        {
            _context.Insumos.Remove(insumo);
            return Task.CompletedTask;
        }

        public async Task SalvarAsync()
        {
            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateException ex) when (ViolouNomeUnico(ex))
            {
                throw new NomeDuplicadoException(ex);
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
