/*
  Ajusta um banco criado com a migration antiga 20260319004338_InitialCreate
  (que existiu só nesta branch de desenvolvimento) para o histórico atual:
    20260306105255_Inicial + 20261215222928_AdicionaInsumos

  Não apaga dados. Rode uma vez, no banco certo, antes de subir a API:
    sqlcmd -S <servidor> -d <banco> -E -C -i scripts/ajustar-banco-initialcreate.sql

  Se algum insumo tiver nome com mais de 100 caracteres, unidade com mais de 5
  ou nomes repetidos ignorando maiúsculas, o script para e nada é alterado.
*/
SET XACT_ABORT ON;
BEGIN TRANSACTION;

IF NOT EXISTS (SELECT 1 FROM __EFMigrationsHistory WHERE MigrationId = '20260319004338_InitialCreate')
BEGIN
    PRINT 'Este banco não foi criado com InitialCreate. Nada a fazer.';
    COMMIT;
    RETURN;
END

IF EXISTS (SELECT 1 FROM Insumos WHERE LEN(Nome) > 100 OR LEN(UnidadeMedida) > 5)
    THROW 50001, 'Há insumos com nome acima de 100 caracteres ou unidade acima de 5. Corrija antes.', 1;

IF EXISTS (SELECT UPPER(Nome) FROM Insumos GROUP BY UPPER(Nome) HAVING COUNT(*) > 1)
    THROW 50002, 'Há insumos com nome repetido. Corrija antes de criar o índice único.', 1;

-- Mesmo esquema que a migration AdicionaInsumos deixa
ALTER TABLE ItensReceita ALTER COLUMN Quantidade decimal(18,4) NOT NULL;
ALTER TABLE Insumos ALTER COLUMN Nome nvarchar(100) NOT NULL;
ALTER TABLE Insumos ALTER COLUMN UnidadeMedida nvarchar(5) NOT NULL;
CREATE UNIQUE INDEX IX_Insumos_Nome ON Insumos (Nome);

-- Troca o histórico antigo pelo atual
DELETE FROM __EFMigrationsHistory WHERE MigrationId = '20260319004338_InitialCreate';
INSERT INTO __EFMigrationsHistory (MigrationId, ProductVersion) VALUES
    ('20260306105255_Inicial', '8.0.24'),
    ('20261215222928_AdicionaInsumos', '8.0.5');

COMMIT;
PRINT 'Histórico ajustado.';
