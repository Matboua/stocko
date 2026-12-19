-- À exécuter sur la base existante. Une nouvelle exécution conserve les archives.
USE StockoDB;
GO
IF COL_LENGTH(N'dbo.Produit', N'Actif') IS NULL
BEGIN
    ALTER TABLE dbo.Produit ADD Actif BIT NOT NULL DEFAULT 1 WITH VALUES;
END;
GO
