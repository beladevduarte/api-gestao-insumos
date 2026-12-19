using Microsoft.EntityFrameworkCore;
using OrdensProducao.Api.Models;

namespace OrdensProducao.Api.Data
{
    public class AppDbContext : DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

        public DbSet<OrdemProducao> Ordens { get; set; }
        public DbSet<ItemReceita> ItensReceita { get; set; }
        public DbSet<Insumo> Insumos { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.Entity<Insumo>(insumo =>
            {
                insumo.Property(i => i.Nome).HasMaxLength(100).IsRequired();
                insumo.Property(i => i.UnidadeMedida).HasMaxLength(5).IsRequired();
                insumo.Property(i => i.Custo).HasPrecision(18, 2);

                // No SQL Server a collation padrão não diferencia maiúsculas, então o índice
                // garante o nome único mesmo se duas requisições chegarem ao mesmo tempo.
                insumo.HasIndex(i => i.Nome).IsUnique();
            });

            modelBuilder.Entity<ItemReceita>()
                .Property(i => i.Quantidade)
                .HasPrecision(18, 4);
        }
    }
}