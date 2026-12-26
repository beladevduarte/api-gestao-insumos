using Microsoft.EntityFrameworkCore;

namespace OrdensProducao.Api.Repositorios
{
    internal static class TraducaoDeConcorrencia
    {
        // O EF dá a mesma exceção para "alterado" e "excluído"; a releitura diz qual dos dois foi.
        public static async Task<ConcorrenciaException> ParaConcorrenciaAsync(
            this DbUpdateConcurrencyException ex, CancellationToken ct)
        {
            var noBanco = await ex.Entries[0].GetDatabaseValuesAsync(ct);
            return new ConcorrenciaException(excluido: noBanco is null, ex);
        }
    }
}
