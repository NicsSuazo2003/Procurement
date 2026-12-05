using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Drmc.Procurement.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class PlanningLifecycle : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(
                @"IF NOT EXISTS (
                      SELECT 1 FROM [__EFMigrationsHistory]
                      WHERE [MigrationId] = N'20261130005747_PlanningLifecycle')
                  BEGIN
                      IF COL_LENGTH(N'dbo.PPMPs', N'ApprovedWFPBudget') IS NULL
                          ALTER TABLE [PPMPs] ADD [ApprovedWFPBudget] decimal(18,2) NULL;
                      IF COL_LENGTH(N'dbo.PPMPs', N'PBDCApprovedAt') IS NULL
                          ALTER TABLE [PPMPs] ADD [PBDCApprovedAt] datetime2 NULL;
                      IF COL_LENGTH(N'dbo.PPMPs', N'PBDCRecordNumber') IS NULL
                          ALTER TABLE [PPMPs] ADD [PBDCRecordNumber] nvarchar(100) NULL;
                      IF COL_LENGTH(N'dbo.PPMPs', N'PBDCRemarks') IS NULL
                          ALTER TABLE [PPMPs] ADD [PBDCRemarks] nvarchar(2000) NULL;
                      IF COL_LENGTH(N'dbo.PPMPs', N'PBDCReviewedAt') IS NULL
                          ALTER TABLE [PPMPs] ADD [PBDCReviewedAt] datetime2 NULL;
                      IF COL_LENGTH(N'dbo.PPMPs', N'PBDCStatus') IS NULL
                          ALTER TABLE [PPMPs] ADD [PBDCStatus] nvarchar(30) NOT NULL
                              CONSTRAINT [DF_PPMPs_PBDCStatus] DEFAULT N'Not Submitted';
                      IF COL_LENGTH(N'dbo.PPMPs', N'PPMPNumber') IS NULL
                          ALTER TABLE [PPMPs] ADD [PPMPNumber] nvarchar(100) NULL;
                      IF COL_LENGTH(N'dbo.PPMPs', N'PlanType') IS NULL
                          ALTER TABLE [PPMPs] ADD [PlanType] nvarchar(20) NOT NULL
                              CONSTRAINT [DF_PPMPs_PlanType] DEFAULT N'Indicative';
                      IF COL_LENGTH(N'dbo.APPs', N'APPType') IS NULL
                          ALTER TABLE [APPs] ADD [APPType] nvarchar(30) NOT NULL
                              CONSTRAINT [DF_APPs_APPType] DEFAULT N'Indicative';
                      IF COL_LENGTH(N'dbo.APPs', N'RevisedReason') IS NULL
                          ALTER TABLE [APPs] ADD [RevisedReason] nvarchar(2000) NULL;

                      IF OBJECT_ID(N'[APPApprovals]', N'U') IS NULL
                      BEGIN
                          CREATE TABLE [APPApprovals] (
                              [APPApprovalId] int NOT NULL IDENTITY(1,1),
                              [APPId] int NOT NULL,
                              [ApprovedBy] int NOT NULL,
                              [ApprovalStage] nvarchar(50) NOT NULL,
                              [Action] nvarchar(30) NOT NULL,
                              [Remarks] nvarchar(2000) NULL,
                              [ActedAt] datetime2 NOT NULL,
                              CONSTRAINT [PK_APPApprovals] PRIMARY KEY ([APPApprovalId]),
                              CONSTRAINT [FK_APPApprovals_APPs_APPId] FOREIGN KEY ([APPId])
                                  REFERENCES [APPs] ([APPId]) ON DELETE CASCADE,
                              CONSTRAINT [FK_APPApprovals_Users_ApprovedBy] FOREIGN KEY ([ApprovedBy])
                                  REFERENCES [Users] ([UserId]) ON DELETE NO ACTION
                          );
                      END;

                      IF OBJECT_ID(N'[APPDistributions]', N'U') IS NULL
                      BEGIN
                          CREATE TABLE [APPDistributions] (
                              [APPDistributionId] int NOT NULL IDENTITY(1,1),
                              [APPId] int NOT NULL,
                              [RecipientUnit] nvarchar(100) NOT NULL,
                              [DistributedAt] datetime2 NOT NULL,
                              [DistributedBy] int NOT NULL,
                              [AcknowledgedAt] datetime2 NULL,
                              [AcknowledgedBy] int NULL,
                              [Remarks] nvarchar(2000) NULL,
                              CONSTRAINT [PK_APPDistributions] PRIMARY KEY ([APPDistributionId]),
                              CONSTRAINT [FK_APPDistributions_APPs_APPId] FOREIGN KEY ([APPId])
                                  REFERENCES [APPs] ([APPId]) ON DELETE CASCADE,
                              CONSTRAINT [FK_APPDistributions_Users_AcknowledgedBy] FOREIGN KEY ([AcknowledgedBy])
                                  REFERENCES [Users] ([UserId]) ON DELETE NO ACTION,
                              CONSTRAINT [FK_APPDistributions_Users_DistributedBy] FOREIGN KEY ([DistributedBy])
                                  REFERENCES [Users] ([UserId]) ON DELETE NO ACTION
                          );
                      END;

                      IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE [name] = N'IX_APPApprovals_APPId' AND [object_id] = OBJECT_ID(N'[APPApprovals]'))
                          CREATE INDEX [IX_APPApprovals_APPId] ON [APPApprovals] ([APPId]);
                      IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE [name] = N'IX_APPApprovals_ApprovedBy' AND [object_id] = OBJECT_ID(N'[APPApprovals]'))
                          CREATE INDEX [IX_APPApprovals_ApprovedBy] ON [APPApprovals] ([ApprovedBy]);
                      IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE [name] = N'IX_APPDistributions_AcknowledgedBy' AND [object_id] = OBJECT_ID(N'[APPDistributions]'))
                          CREATE INDEX [IX_APPDistributions_AcknowledgedBy] ON [APPDistributions] ([AcknowledgedBy]);
                      IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE [name] = N'IX_APPDistributions_APPId' AND [object_id] = OBJECT_ID(N'[APPDistributions]'))
                          CREATE INDEX [IX_APPDistributions_APPId] ON [APPDistributions] ([APPId]);
                      IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE [name] = N'IX_APPDistributions_DistributedBy' AND [object_id] = OBJECT_ID(N'[APPDistributions]'))
                          CREATE INDEX [IX_APPDistributions_DistributedBy] ON [APPDistributions] ([DistributedBy]);
                  END;

                  IF NOT EXISTS (SELECT 1 FROM [Roles] WHERE [RoleName] = N'PBDC')
                  INSERT INTO [Roles] ([RoleName], [Description])
                  VALUES (N'PBDC', N'Reconciles PPMP requests with the approved Work and Financial Plan.');

                  IF NOT EXISTS (SELECT 1 FROM [Roles] WHERE [RoleName] = N'BAC')
                  INSERT INTO [Roles] ([RoleName], [Description])
                  VALUES (N'BAC', N'Reviews and recommends procurement plans.');

                  IF NOT EXISTS (SELECT 1 FROM [Roles] WHERE [RoleName] = N'Medical Center Chief')
                  INSERT INTO [Roles] ([RoleName], [Description])
                  VALUES (N'Medical Center Chief', N'Approves the Annual Procurement Plan.');

                  IF NOT EXISTS (SELECT 1 FROM [Roles] WHERE [RoleName] = N'Procurement Staff')
                  INSERT INTO [Roles] ([RoleName], [Description])
                  VALUES (N'Procurement Staff', N'Procurement Unit staff.');

                  IF NOT EXISTS (SELECT 1 FROM [Roles] WHERE [RoleName] = N'System Administrator')
                  INSERT INTO [Roles] ([RoleName], [Description])
                  VALUES (N'System Administrator', N'System administration.');

                  IF NOT EXISTS (SELECT 1 FROM [Roles] WHERE [RoleName] = N'End-user')
                  INSERT INTO [Roles] ([RoleName], [Description])
                  VALUES (N'End-user', N'Department request preparer.');

                  IF NOT EXISTS (SELECT 1 FROM [Roles] WHERE [RoleName] = N'Unit Head')
                  INSERT INTO [Roles] ([RoleName], [Description])
                  VALUES (N'Unit Head', N'Unit head approver.');

                  IF NOT EXISTS (SELECT 1 FROM [PlanningYears] WHERE [Year] = 2027)
                  INSERT INTO [PlanningYears] ([Year], [Status])
                  VALUES (2027, N'Open');");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(
                @"IF NOT EXISTS (
                      SELECT 1 FROM [__EFMigrationsHistory]
                      WHERE [MigrationId] = N'20261130005747_PlanningLifecycle')
                  BEGIN
                      IF OBJECT_ID(N'[APPApprovals]', N'U') IS NOT NULL DROP TABLE [APPApprovals];
                      IF OBJECT_ID(N'[APPDistributions]', N'U') IS NOT NULL DROP TABLE [APPDistributions];
                      IF COL_LENGTH(N'dbo.PPMPs', N'ApprovedWFPBudget') IS NOT NULL ALTER TABLE [PPMPs] DROP COLUMN [ApprovedWFPBudget];
                      IF COL_LENGTH(N'dbo.PPMPs', N'PBDCApprovedAt') IS NOT NULL ALTER TABLE [PPMPs] DROP COLUMN [PBDCApprovedAt];
                      IF COL_LENGTH(N'dbo.PPMPs', N'PBDCRecordNumber') IS NOT NULL ALTER TABLE [PPMPs] DROP COLUMN [PBDCRecordNumber];
                      IF COL_LENGTH(N'dbo.PPMPs', N'PBDCRemarks') IS NOT NULL ALTER TABLE [PPMPs] DROP COLUMN [PBDCRemarks];
                      IF COL_LENGTH(N'dbo.PPMPs', N'PBDCReviewedAt') IS NOT NULL ALTER TABLE [PPMPs] DROP COLUMN [PBDCReviewedAt];
                      IF COL_LENGTH(N'dbo.PPMPs', N'PBDCStatus') IS NOT NULL ALTER TABLE [PPMPs] DROP COLUMN [PBDCStatus];
                      IF COL_LENGTH(N'dbo.PPMPs', N'PPMPNumber') IS NOT NULL ALTER TABLE [PPMPs] DROP COLUMN [PPMPNumber];
                      IF COL_LENGTH(N'dbo.PPMPs', N'PlanType') IS NOT NULL ALTER TABLE [PPMPs] DROP COLUMN [PlanType];
                      IF COL_LENGTH(N'dbo.APPs', N'APPType') IS NOT NULL ALTER TABLE [APPs] DROP COLUMN [APPType];
                      IF COL_LENGTH(N'dbo.APPs', N'RevisedReason') IS NOT NULL ALTER TABLE [APPs] DROP COLUMN [RevisedReason];
                      DELETE FROM [Roles]
                      WHERE [RoleName] IN (
                          N'PBDC', N'BAC', N'Medical Center Chief',
                          N'Procurement Staff', N'System Administrator',
                          N'End-user', N'Unit Head')
                        AND NOT EXISTS (
                          SELECT 1 FROM [UserRoles] AS userRole
                          WHERE userRole.[RoleId] = [Roles].[RoleId]);
                  END;");
        }
    }
}
