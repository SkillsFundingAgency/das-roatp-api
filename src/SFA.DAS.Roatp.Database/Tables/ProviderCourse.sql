CREATE TABLE [dbo].[ProviderCourse]
(
    [Id] INT IDENTITY(1,1) NOT NULL,
    [ProviderId] INT NOT NULL,
    [LarsCode] NVARCHAR(10) NOT NULL,
    [StandardInfoUrl] VARCHAR(500) NULL,
    [ContactUsEmail] VARCHAR(300) NULL,
    [ContactUsPhoneNumber] VARCHAR(50) NULL,
    [IsApprovedByRegulator] BIT NULL,
    [IsImported] BIT NOT NULL DEFAULT 0,
    [HasPortableFlexiJobOption] BIT NOT NULL DEFAULT 0, 
    [CreatedDate] DATETIME2 NOT NULL DEFAULT GETUTCDATE(),
    [HasOnlineDeliveryOption] Bit DEFAULT 0 NOT NULL,
    [Ukprn] INT NULL,
    [DeletedDate] DATETIME2 NULL,
    [IsDeleted] AS CAST(CASE WHEN [DeletedDate] IS NULL THEN 0 ELSE 1 END AS BIT) PERSISTED,
    CONSTRAINT PK_ProviderCourse PRIMARY KEY (Id),
    CONSTRAINT FK_ProviderCourse_Provider FOREIGN KEY (ProviderId) REFERENCES [Provider] (Id)
);
GO

CREATE UNIQUE INDEX UK_ProviderCourse_ProviderId_LarsCode
ON [dbo].[ProviderCourse] ([ProviderId], [LarsCode])
WHERE [DeletedDate] IS NULL;
GO

CREATE NONCLUSTERED INDEX IX_ProviderCourse_StatusId_ProviderTypeId
ON [dbo].[ProviderCourse] ([LarsCode],[ProviderId])
INCLUDE ([Id],[CreatedDate],[IsDeleted]);
GO

CREATE UNIQUE INDEX IXU_ProviderCourse_Ukprn_LarsCode 
ON [dbo].[ProviderCourse] ([Ukprn],[Larscode])
INCLUDE ([ProviderId],[IsDeleted])
WHERE [Ukprn] IS NOT NULL AND [DeletedDate] IS NULL;
GO
