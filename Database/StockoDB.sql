IF DB_ID(N'StockoDB') IS NULL
    EXEC(N'CREATE DATABASE StockoDB');
GO
USE StockoDB;
GO
SET XACT_ABORT ON;
BEGIN TRANSACTION;

IF EXISTS (SELECT 1 FROM sys.tables WHERE is_ms_shipped = 0)
    THROW 50001, N'Initialisation annulée : la base contient déjà des tables.', 1;

CREATE TABLE dbo.Categorie (
    Id int IDENTITY(1,1) PRIMARY KEY,
    Nom nvarchar(100) NOT NULL
);

CREATE TABLE dbo.Fournisseur (
    Id int IDENTITY(1,1) PRIMARY KEY,
    Nom nvarchar(100) NOT NULL,
    Telephone nvarchar(20) NOT NULL,
    Email nvarchar(254) NOT NULL
);

CREATE TABLE dbo.Produit (
    Id int IDENTITY(1,1) PRIMARY KEY,
    Nom nvarchar(120) NOT NULL,
    Prix decimal(12,2) NOT NULL CHECK (Prix > 0),
    Quantite int NOT NULL DEFAULT 0 CHECK (Quantite >= 0),
    CategorieId int NOT NULL REFERENCES dbo.Categorie(Id),
    FournisseurId int NOT NULL REFERENCES dbo.Fournisseur(Id),
    Actif BIT NOT NULL DEFAULT 1
);

CREATE TABLE dbo.MouvementStock (
    Id int IDENTITY(1,1) PRIMARY KEY,
    ProduitId int NOT NULL REFERENCES dbo.Produit(Id),
    [Type] nvarchar(10) NOT NULL CHECK ([Type] IN (N'Entrée', N'Sortie')),
    Quantite int NOT NULL CHECK (Quantite > 0),
    [Date] datetime2(0) NOT NULL DEFAULT SYSDATETIME()
);

INSERT INTO dbo.Categorie (Nom) VALUES (N'Papeterie'), (N'Informatique');
INSERT INTO dbo.Fournisseur (Nom, Telephone, Email) VALUES
    (N'Atlas Bureau', N'0522000001', N'contact@atlas-bureau.example'),
    (N'Casa Micro', N'0522000002', N'ventes@casa-micro.example');

INSERT INTO dbo.Produit (Nom, Prix, Quantite, CategorieId, FournisseurId) VALUES
    (N'Ramette A4 500 feuilles', 49.90, 18, 1, 1),
    (N'Souris USB', 85.00, 10, 2, 2),
    (N'Clavier AZERTY', 145.00, 5, 2, 2);

INSERT INTO dbo.MouvementStock (ProduitId, [Type], Quantite, [Date]) VALUES
    (1, N'Entrée', 20, '2026-12-01T09:00:00'),
    (2, N'Entrée', 10, '2026-12-01T09:15:00'),
    (3, N'Entrée', 5, '2026-12-01T09:30:00'),
    (1, N'Sortie', 2, '2026-12-02T11:00:00');

COMMIT TRANSACTION;
GO
