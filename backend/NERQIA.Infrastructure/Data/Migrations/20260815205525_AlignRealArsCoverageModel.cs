using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NERQIA.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class AlignRealArsCoverageModel : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(
                """
                IF COL_LENGTH('dbo.ArsPlans', 'CoverageSummary') IS NULL
                BEGIN
                    ALTER TABLE [dbo].[ArsPlans]
                    ADD [CoverageSummary] nvarchar(500) NULL;
                END;

                IF COL_LENGTH('dbo.ArsPlans', 'SourceUrl') IS NULL
                BEGIN
                    ALTER TABLE [dbo].[ArsPlans]
                    ADD [SourceUrl] nvarchar(500) NULL;
                END;

                IF COL_LENGTH('dbo.ArsPlans', 'VerifiedAt') IS NULL
                BEGIN
                    ALTER TABLE [dbo].[ArsPlans]
                    ADD [VerifiedAt] date NULL;
                END;

                IF OBJECT_ID(N'[dbo].[ArsPlanCoverages]', N'U') IS NULL
                BEGIN
                    CREATE TABLE [dbo].[ArsPlanCoverages]
                    (
                        [Id] uniqueidentifier NOT NULL,
                        [ArsPlanId] uniqueidentifier NOT NULL,
                        [Category] nvarchar(80) NOT NULL,
                        [ServiceName] nvarchar(160) NOT NULL,
                        [CoverageText] nvarchar(600) NOT NULL,
                        [CoveragePercentage] decimal(5,2) NULL,
                        [LimitAmount] decimal(14,2) NULL,
                        [LimitUnit] nvarchar(100) NULL,
                        [RequiresAuthorization] bit NULL,
                        [SourceUrl] nvarchar(500) NOT NULL,
                        [VerifiedAt] date NOT NULL,
                        [SourceTag] nvarchar(80) NOT NULL,
                        CONSTRAINT [PK_ArsPlanCoverages]
                            PRIMARY KEY ([Id])
                    );
                END;

                IF NOT EXISTS
                (
                    SELECT 1
                    FROM sys.indexes
                    WHERE [name] = N'IX_ArsPlanCoverages_ArsPlanId'
                      AND [object_id] = OBJECT_ID(N'[dbo].[ArsPlanCoverages]')
                )
                BEGIN
                    CREATE INDEX [IX_ArsPlanCoverages_ArsPlanId]
                    ON [dbo].[ArsPlanCoverages] ([ArsPlanId]);
                END;

                IF NOT EXISTS
                (
                    SELECT 1
                    FROM sys.foreign_keys
                    WHERE [name] = N'FK_ArsPlanCoverages_ArsPlans'
                      AND [parent_object_id] = OBJECT_ID(N'[dbo].[ArsPlanCoverages]')
                )
                BEGIN
                    ALTER TABLE [dbo].[ArsPlanCoverages]
                    ADD CONSTRAINT [FK_ArsPlanCoverages_ArsPlans]
                    FOREIGN KEY ([ArsPlanId])
                    REFERENCES [dbo].[ArsPlans] ([Id])
                    ON DELETE NO ACTION;
                END;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Intencionalmente vacío.
            // Esta migración alinea EF Core con una estructura ARS que puede
            // existir previamente y contener información de cobertura real.
            // Un rollback automático no debe eliminar esos datos.
        }
    }
}