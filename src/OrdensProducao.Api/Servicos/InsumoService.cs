using OrdensProducao.Api.Dtos;
using OrdensProducao.Api.Models;
using OrdensProducao.Api.Repositorios;

namespace OrdensProducao.Api.Servicos
{
    public class InsumoService
    {
        private const string NaoEncontrado = "Insumo não encontrado. Ele pode ter sido excluído por outra pessoa.";
        private const string Alterado =
            "O insumo foi alterado por outra pessoa. Carregue os dados atuais e tente de novo.";

        private readonly IInsumoRepository _repositorio;

        public InsumoService(IInsumoRepository repositorio)
        {
            _repositorio = repositorio;
        }

        public async Task<PaginaResponse<InsumoResponse>> ListarAsync(
            string? busca, int pagina, int tamanho, CancellationToken ct = default)
        {
            var paginacao = Paginacao.Ajustar(pagina, tamanho);
            var (itens, total) = await _repositorio.BuscarAsync(busca, paginacao.Pular, paginacao.Tamanho, ct);
            return new PaginaResponse<InsumoResponse>(
                itens.Select(ParaResponse).ToList(), total, paginacao.Pagina, paginacao.Tamanho);
        }

        public async Task<Resultado<InsumoResponse>> ObterAsync(int id, CancellationToken ct = default)
        {
            var insumo = await _repositorio.ObterAsync(id, ct);
            return insumo is null
                ? Resultado<InsumoResponse>.NaoEncontrado(NaoEncontrado)
                : Resultado<InsumoResponse>.Ok(ParaResponse(insumo));
        }

        public async Task<Resultado<InsumoResponse>> CriarAsync(InsumoRequest? request, CancellationToken ct = default)
        {
            var (dados, erros) = InsumoValidador.Validar(request);
            if (dados is null)
                return Resultado<InsumoResponse>.Invalido(erros);

            if (await _repositorio.ExisteNomeAsync(dados.Nome, ct: ct))
                return Resultado<InsumoResponse>.Conflito(NomeRepetido(dados.Nome));

            var insumo = new Insumo
            {
                Nome = dados.Nome,
                UnidadeMedida = dados.UnidadeMedida,
                Custo = dados.Custo
            };

            _repositorio.Adicionar(insumo);
            try
            {
                await _repositorio.SalvarAsync(ct);
            }
            catch (NomeDuplicadoException)
            {
                return Resultado<InsumoResponse>.Conflito(NomeRepetido(dados.Nome));
            }

            return Resultado<InsumoResponse>.Ok(ParaResponse(insumo));
        }

        // versaoEsperada vem do If-Match: é a versão que a pessoa estava vendo ao editar.
        // Sem ela, a API aceita a edição sobre os dados atuais.
        public async Task<Resultado<InsumoResponse>> AtualizarAsync(
            int id, InsumoRequest? request, int? versaoEsperada = null, CancellationToken ct = default)
        {
            var (dados, erros) = InsumoValidador.Validar(request);
            if (dados is null)
                return Resultado<InsumoResponse>.Invalido(erros);

            var insumo = await _repositorio.ObterAsync(id, ct);
            if (insumo is null)
                return Resultado<InsumoResponse>.NaoEncontrado(NaoEncontrado);

            if (versaoEsperada is not null && versaoEsperada != insumo.Versao)
                return Resultado<InsumoResponse>.VersaoAntiga(Alterado);

            if (await _repositorio.ExisteNomeAsync(dados.Nome, ignorarId: id, ct))
                return Resultado<InsumoResponse>.Conflito(NomeRepetido(dados.Nome));

            insumo.Nome = dados.Nome;
            insumo.UnidadeMedida = dados.UnidadeMedida;
            insumo.Custo = dados.Custo;
            insumo.Versao++;
            try
            {
                await _repositorio.SalvarAsync(ct);
            }
            catch (NomeDuplicadoException)
            {
                return Resultado<InsumoResponse>.Conflito(NomeRepetido(dados.Nome));
            }
            catch (ConcorrenciaException ex)
            {
                return FalhaDeConcorrencia<InsumoResponse>(ex, versaoEsperada);
            }

            return Resultado<InsumoResponse>.Ok(ParaResponse(insumo));
        }

        public async Task<Resultado<bool>> ExcluirAsync(int id, int? versaoEsperada = null, CancellationToken ct = default)
        {
            var insumo = await _repositorio.ObterAsync(id, ct);
            if (insumo is null)
                return Resultado<bool>.NaoEncontrado(NaoEncontrado);

            if (versaoEsperada is not null && versaoEsperada != insumo.Versao)
                return Resultado<bool>.VersaoAntiga(Alterado);

            _repositorio.Remover(insumo);
            try
            {
                await _repositorio.SalvarAsync(ct);
            }
            catch (ConcorrenciaException ex)
            {
                return FalhaDeConcorrencia<bool>(ex, versaoEsperada);
            }

            return Resultado<bool>.Ok(true);
        }

        // Outra requisição mudou o registro entre a leitura e a gravação desta.
        private static Resultado<T> FalhaDeConcorrencia<T>(ConcorrenciaException ex, int? versaoEsperada)
        {
            if (ex.Excluido)
                return Resultado<T>.NaoEncontrado(NaoEncontrado);

            // 412 só faz sentido para quem mandou a condição (If-Match).
            return versaoEsperada is null
                ? Resultado<T>.Conflito(Alterado)
                : Resultado<T>.VersaoAntiga(Alterado);
        }

        private static string NomeRepetido(string nome) => $"Já existe um insumo com o nome \"{nome}\".";

        private static InsumoResponse ParaResponse(Insumo i) =>
            new(i.Id, i.Nome, i.UnidadeMedida, i.Custo, i.Versao);
    }
}
