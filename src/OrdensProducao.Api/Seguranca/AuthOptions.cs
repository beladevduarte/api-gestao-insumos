using System.Text;

namespace OrdensProducao.Api.Seguranca
{
    // Seção "Auth" da configuração. Em produção tudo vem de variável de ambiente
    // (Auth__Usuario, Auth__SenhaHash, Auth__ChaveJwt).
    public class AuthOptions
    {
        public const string Secao = "Auth";
        public const int TamanhoMinimoDaChave = 32;

        public string Usuario { get; set; } = string.Empty;
        // Hash gerado com: dotnet run --project src/OrdensProducao.Api -- --gerar-hash-senha
        public string SenhaHash { get; set; } = string.Empty;
        public string ChaveJwt { get; set; } = string.Empty;
        public string Emissor { get; set; } = "ordens-producao-api";
        public string Publico { get; set; } = "ordens-producao-front";
        public int MinutosDeValidade { get; set; } = 60;

        public byte[] ChaveEmBytes() => Encoding.UTF8.GetBytes(ChaveJwt);

        // A API não sobe com autenticação mal configurada: melhor falhar na subida
        // do que aceitar uma chave fraca em produção.
        public void Validar()
        {
            var faltando = new List<string>();
            if (string.IsNullOrWhiteSpace(Usuario)) faltando.Add("Auth__Usuario");
            if (string.IsNullOrWhiteSpace(SenhaHash)) faltando.Add("Auth__SenhaHash");
            if (ChaveEmBytes().Length < TamanhoMinimoDaChave) faltando.Add($"Auth__ChaveJwt (mínimo de {TamanhoMinimoDaChave} caracteres)");
            if (MinutosDeValidade <= 0) faltando.Add("Auth__MinutosDeValidade (maior que zero)");

            if (faltando.Count > 0)
                throw new InvalidOperationException("Autenticação não configurada: " + string.Join(", ", faltando) + ".");
        }
    }
}
