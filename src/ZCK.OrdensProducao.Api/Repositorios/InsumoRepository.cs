using Microsoft.EntityFrameworkCore;
using ZCK.OrdensProducao.Api.Data;
using ZCK.OrdensProducao.Api.Models;

namespace ZCK.OrdensProducao.Api.Repositorios
{
    public class InsumoRepository : IInsumoRepository
    {
        private readonly AppDbContext _context;

        public InsumoRepository(AppDbContext context)
        {
            _context = context;
        }

        public Task<List<Insumo>> ListarAsync() =>
            _context.Insumos.AsNoTracking().OrderBy(i => i.Nome).ToListAsync();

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

        public Task SalvarAsync() => _context.SaveChangesAsync();
    }
}
