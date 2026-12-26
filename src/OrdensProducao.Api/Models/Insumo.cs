using System.ComponentModel.DataAnnotations;

namespace OrdensProducao.Api.Models
{
    public class Insumo
    {
        public int Id { get; set; } 
        public string Nome { get; set; } = string.Empty;
        public string UnidadeMedida { get; set; } = string.Empty;
        public decimal Custo { get; set; } 
        // Sobe a cada alteração. Vai no ETag e impede que uma edição apague a de outra pessoa.
        public int Versao { get; set; } = 1;
    }
}