namespace OrdensProducao.Api.Repositorios
{
    // O registro mudou ou foi excluído entre a leitura e a gravação.
    public class ConcorrenciaException : Exception
    {
        public bool Excluido { get; }

        public ConcorrenciaException(bool excluido, Exception interna)
            : base("O registro foi alterado por outra requisição.", interna)
        {
            Excluido = excluido;
        }
    }
}
