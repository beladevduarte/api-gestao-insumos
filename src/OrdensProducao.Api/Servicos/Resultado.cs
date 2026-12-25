namespace OrdensProducao.Api.Servicos
{
    public enum TipoFalha
    {
        Nenhuma,
        Validacao,
        NaoEncontrado,
        Conflito,
        VersaoAntiga
    }

    // Resultado de uma operação de regra, sem depender de HTTP.
    // O controller traduz TipoFalha para o status code.
    public class Resultado<T>
    {
        public T? Valor { get; private init; }
        public TipoFalha Falha { get; private init; }
        public string? Mensagem { get; private init; }
        public IReadOnlyDictionary<string, string[]> Erros { get; private init; } =
            new Dictionary<string, string[]>();

        public bool Sucesso => Falha == TipoFalha.Nenhuma;

        public static Resultado<T> Ok(T valor) => new() { Valor = valor };

        public static Resultado<T> Invalido(IReadOnlyDictionary<string, string[]> erros) =>
            new() { Falha = TipoFalha.Validacao, Erros = erros, Mensagem = "Dados inválidos." };

        public static Resultado<T> NaoEncontrado(string mensagem) =>
            new() { Falha = TipoFalha.NaoEncontrado, Mensagem = mensagem };

        public static Resultado<T> VersaoAntiga(string mensagem) =>
            new() { Falha = TipoFalha.VersaoAntiga, Mensagem = mensagem };

        public static Resultado<T> Conflito(string mensagem) =>
            new() { Falha = TipoFalha.Conflito, Mensagem = mensagem };
    }
}
