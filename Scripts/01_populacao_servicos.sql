/* =============================================================================
   StudioHair — Script de população inicial de SERVIÇOS
   -----------------------------------------------------------------------------
   Pré-requisito: banco criado pelas migrations (Update-Database).
   Banco padrão : StudioHairDb (altere o USE abaixo se usar outro nome).

   • Idempotente: só insere os serviços que ainda não existem (comparando pelo
     nome, que é único). Pode ser executado mais de uma vez sem duplicar dados.
   • Não depende de IDs fixos: os Ids são gerados pelo IDENTITY da tabela.
   • A aplicação também cadastra estes mesmos serviços automaticamente na
     primeira execução (Seed em C#), quando a tabela Services está vazia.
   ============================================================================= */

USE [StudioHairDb];
GO

SET NOCOUNT ON;
SET XACT_ABORT ON;

BEGIN TRANSACTION;

INSERT INTO dbo.Services (Name, Description, Category, Price, DurationMinutes, ImageUrl, IsActive, CreatedAt)
SELECT v.Name, v.Description, v.Category, v.Price, v.DurationMinutes, v.ImageUrl, 1, SYSDATETIME()
FROM (VALUES
    (N'Corte feminino',
     N'Corte personalizado de acordo com o formato do rosto e o estilo desejado, com lavagem e finalização leve.',
     N'Corte', CAST(90.00 AS decimal(10,2)), 60, N'/images/servicos/corte-feminino.svg'),

    (N'Corte masculino',
     N'Corte clássico ou moderno na tesoura e na máquina, com acabamento na nuca e finalização com pomada.',
     N'Corte', CAST(55.00 AS decimal(10,2)), 40, N'/images/servicos/corte-masculino.svg'),

    (N'Escova',
     N'Escova modeladora lisa ou com ondas, com protetor térmico para um brilho bonito e duradouro.',
     N'Finalizacao', CAST(60.00 AS decimal(10,2)), 45, N'/images/servicos/escova.svg'),

    (N'Hidratação',
     N'Tratamento de reposição de água e nutrientes para fios ressecados, devolvendo maciez, leveza e brilho.',
     N'Tratamento', CAST(85.00 AS decimal(10,2)), 60, N'/images/servicos/hidratacao.svg'),

    (N'Coloração',
     N'Coloração completa com produtos profissionais, cobertura de fios brancos e cuidado com a fibra capilar.',
     N'Coloracao', CAST(180.00 AS decimal(10,2)), 120, N'/images/servicos/coloracao.svg'),

    (N'Progressiva',
     N'Alisamento progressivo que reduz o volume e o frizz, com resultado natural, alinhado e duradouro.',
     N'Quimica', CAST(250.00 AS decimal(10,2)), 180, N'/images/servicos/progressiva.svg')
) AS v (Name, Description, Category, Price, DurationMinutes, ImageUrl)
WHERE NOT EXISTS (SELECT 1 FROM dbo.Services AS s WHERE s.Name = v.Name);

PRINT CONCAT(@@ROWCOUNT, ' serviço(s) inserido(s).');

COMMIT TRANSACTION;
GO

-- Conferência
SELECT Id, Name, Category, Price, DurationMinutes, IsActive, ImageUrl
FROM dbo.Services
ORDER BY Name;
GO
