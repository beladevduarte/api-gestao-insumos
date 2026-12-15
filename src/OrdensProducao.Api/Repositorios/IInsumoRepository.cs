using OrdensProducao.Api.Models;

namespace OrdensProducao.Api.Repositorios
{
    public interface IInsumoRepository
    {
        // Busca por trecho do nome sem diferenciar maiúsculas, ordenada por nome.
        Task<(List<Insumo> Itens, int Total)> BuscarAsync(string? busca, int pular, int pegar);
        Task<Insumo?> ObterAsync(int id);
        // Compara sem diferenciar maiúsculas e minúsculas. ignorarId serve para a edição.
        Task<bool> ExisteNomeAsync(string nome, int? ignorarId = null);
        Task AdicionarAsync(Insumo insumo);
        Task RemoverAsync(Insumo insumo);
        // Lança NomeDuplicadoException se o índice único do nome for violado.
        Task SalvarAsync();
    }

    // Acontece quando dois cadastros com o mesmo nome passam pela checagem ao mesmo tempo
    // e o segundo esbarra no índice único do banco.
    public class NomeDuplicadoException : Exception
    {
        public NomeDuplicadoException(Exception interna)
            : base("Já existe um insumo com esse nome.", interna) { }
    }
}
