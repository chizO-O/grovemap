IF OBJECT_ID(N'[__EFMigrationsHistory]') IS NULL
BEGIN
    CREATE TABLE [__EFMigrationsHistory] (
        [MigrationId] nvarchar(150) NOT NULL,
        [ProductVersion] nvarchar(32) NOT NULL,
        CONSTRAINT [PK___EFMigrationsHistory] PRIMARY KEY ([MigrationId])
    );
END;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261118181713_InitialTenant'
)
BEGIN
    CREATE TABLE [AspNetRoles] (
        [Id] int NOT NULL IDENTITY,
        [Name] nvarchar(256) NULL,
        [NormalizedName] nvarchar(256) NULL,
        [ConcurrencyStamp] nvarchar(max) NULL,
        CONSTRAINT [PK_AspNetRoles] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261118181713_InitialTenant'
)
BEGIN
    CREATE TABLE [AspNetUsers] (
        [Id] int NOT NULL IDENTITY,
        [FullName] nvarchar(max) NOT NULL,
        [IsActive] bit NOT NULL,
        [UserName] nvarchar(256) NULL,
        [NormalizedUserName] nvarchar(256) NULL,
        [Email] nvarchar(256) NULL,
        [NormalizedEmail] nvarchar(256) NULL,
        [EmailConfirmed] bit NOT NULL,
        [PasswordHash] nvarchar(max) NULL,
        [SecurityStamp] nvarchar(max) NULL,
        [ConcurrencyStamp] nvarchar(max) NULL,
        [PhoneNumber] nvarchar(max) NULL,
        [PhoneNumberConfirmed] bit NOT NULL,
        [TwoFactorEnabled] bit NOT NULL,
        [LockoutEnd] datetimeoffset NULL,
        [LockoutEnabled] bit NOT NULL,
        [AccessFailedCount] int NOT NULL,
        CONSTRAINT [PK_AspNetUsers] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261118181713_InitialTenant'
)
BEGIN
    CREATE TABLE [Customers] (
        [Id] int NOT NULL IDENTITY,
        [FullName] nvarchar(150) NOT NULL,
        [Email] nvarchar(150) NULL,
        [Phone] nvarchar(30) NULL,
        [Address] nvarchar(250) NULL,
        [CreatedAt] datetime2 NOT NULL,
        CONSTRAINT [PK_Customers] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261118181713_InitialTenant'
)
BEGIN
    CREATE TABLE [Leads] (
        [Id] int NOT NULL IDENTITY,
        [FullName] nvarchar(150) NOT NULL,
        [Contact] nvarchar(150) NULL,
        [ServiceInterest] nvarchar(100) NULL,
        [Source] nvarchar(50) NOT NULL,
        [Stage] nvarchar(30) NOT NULL,
        [Notes] nvarchar(1000) NULL,
        [DateAdded] datetime2 NOT NULL,
        [RecordedBy] nvarchar(256) NULL,
        CONSTRAINT [PK_Leads] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261118181713_InitialTenant'
)
BEGIN
    CREATE TABLE [AspNetRoleClaims] (
        [Id] int NOT NULL IDENTITY,
        [RoleId] int NOT NULL,
        [ClaimType] nvarchar(max) NULL,
        [ClaimValue] nvarchar(max) NULL,
        CONSTRAINT [PK_AspNetRoleClaims] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_AspNetRoleClaims_AspNetRoles_RoleId] FOREIGN KEY ([RoleId]) REFERENCES [AspNetRoles] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261118181713_InitialTenant'
)
BEGIN
    CREATE TABLE [AspNetUserClaims] (
        [Id] int NOT NULL IDENTITY,
        [UserId] int NOT NULL,
        [ClaimType] nvarchar(max) NULL,
        [ClaimValue] nvarchar(max) NULL,
        CONSTRAINT [PK_AspNetUserClaims] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_AspNetUserClaims_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261118181713_InitialTenant'
)
BEGIN
    CREATE TABLE [AspNetUserLogins] (
        [LoginProvider] nvarchar(450) NOT NULL,
        [ProviderKey] nvarchar(450) NOT NULL,
        [ProviderDisplayName] nvarchar(max) NULL,
        [UserId] int NOT NULL,
        CONSTRAINT [PK_AspNetUserLogins] PRIMARY KEY ([LoginProvider], [ProviderKey]),
        CONSTRAINT [FK_AspNetUserLogins_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261118181713_InitialTenant'
)
BEGIN
    CREATE TABLE [AspNetUserRoles] (
        [UserId] int NOT NULL,
        [RoleId] int NOT NULL,
        CONSTRAINT [PK_AspNetUserRoles] PRIMARY KEY ([UserId], [RoleId]),
        CONSTRAINT [FK_AspNetUserRoles_AspNetRoles_RoleId] FOREIGN KEY ([RoleId]) REFERENCES [AspNetRoles] ([Id]) ON DELETE CASCADE,
        CONSTRAINT [FK_AspNetUserRoles_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261118181713_InitialTenant'
)
BEGIN
    CREATE TABLE [AspNetUserTokens] (
        [UserId] int NOT NULL,
        [LoginProvider] nvarchar(450) NOT NULL,
        [Name] nvarchar(450) NOT NULL,
        [Value] nvarchar(max) NULL,
        CONSTRAINT [PK_AspNetUserTokens] PRIMARY KEY ([UserId], [LoginProvider], [Name]),
        CONSTRAINT [FK_AspNetUserTokens_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261118181713_InitialTenant'
)
BEGIN
    CREATE TABLE [FollowUps] (
        [Id] int NOT NULL IDENTITY,
        [CustomerId] int NOT NULL,
        [Subject] nvarchar(150) NOT NULL,
        [Notes] nvarchar(1000) NULL,
        [DueDate] datetime2 NOT NULL,
        [Status] nvarchar(20) NOT NULL,
        [RecordedBy] nvarchar(256) NULL,
        CONSTRAINT [PK_FollowUps] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_FollowUps_Customers_CustomerId] FOREIGN KEY ([CustomerId]) REFERENCES [Customers] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261118181713_InitialTenant'
)
BEGIN
    CREATE TABLE [Inquiries] (
        [Id] int NOT NULL IDENTITY,
        [CustomerId] int NOT NULL,
        [ServiceRequested] nvarchar(100) NOT NULL,
        [InquiryDate] datetime2 NOT NULL,
        [Description] nvarchar(1000) NULL,
        [Status] nvarchar(30) NOT NULL,
        [RecordedBy] nvarchar(256) NULL,
        [CreatedAt] datetime2 NOT NULL,
        CONSTRAINT [PK_Inquiries] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Inquiries_Customers_CustomerId] FOREIGN KEY ([CustomerId]) REFERENCES [Customers] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261118181713_InitialTenant'
)
BEGIN
    CREATE TABLE [ReturnFeedbacks] (
        [Id] int NOT NULL IDENTITY,
        [CustomerId] int NOT NULL,
        [Type] nvarchar(30) NOT NULL,
        [Subject] nvarchar(150) NOT NULL,
        [Details] nvarchar(1000) NULL,
        [Rating] int NOT NULL,
        [Status] nvarchar(30) NOT NULL,
        [DateRecorded] datetime2 NOT NULL,
        [RecordedBy] nvarchar(256) NULL,
        [CreatedAt] datetime2 NOT NULL,
        CONSTRAINT [PK_ReturnFeedbacks] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_ReturnFeedbacks_Customers_CustomerId] FOREIGN KEY ([CustomerId]) REFERENCES [Customers] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261118181713_InitialTenant'
)
BEGIN
    CREATE INDEX [IX_AspNetRoleClaims_RoleId] ON [AspNetRoleClaims] ([RoleId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261118181713_InitialTenant'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [RoleNameIndex] ON [AspNetRoles] ([NormalizedName]) WHERE [NormalizedName] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261118181713_InitialTenant'
)
BEGIN
    CREATE INDEX [IX_AspNetUserClaims_UserId] ON [AspNetUserClaims] ([UserId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261118181713_InitialTenant'
)
BEGIN
    CREATE INDEX [IX_AspNetUserLogins_UserId] ON [AspNetUserLogins] ([UserId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261118181713_InitialTenant'
)
BEGIN
    CREATE INDEX [IX_AspNetUserRoles_RoleId] ON [AspNetUserRoles] ([RoleId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261118181713_InitialTenant'
)
BEGIN
    CREATE INDEX [EmailIndex] ON [AspNetUsers] ([NormalizedEmail]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261118181713_InitialTenant'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [UserNameIndex] ON [AspNetUsers] ([NormalizedUserName]) WHERE [NormalizedUserName] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261118181713_InitialTenant'
)
BEGIN
    CREATE INDEX [IX_FollowUps_CustomerId] ON [FollowUps] ([CustomerId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261118181713_InitialTenant'
)
BEGIN
    CREATE INDEX [IX_Inquiries_CustomerId] ON [Inquiries] ([CustomerId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261118181713_InitialTenant'
)
BEGIN
    CREATE INDEX [IX_ReturnFeedbacks_CustomerId] ON [ReturnFeedbacks] ([CustomerId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261118181713_InitialTenant'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261118181713_InitialTenant', N'10.0.0');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261119093940_AddPrintOrders'
)
BEGIN
    CREATE TABLE [PrintOrders] (
        [Id] int NOT NULL IDENTITY,
        [SyncId] uniqueidentifier NOT NULL,
        [OrderNumber] nvarchar(30) NOT NULL,
        [CustomerId] int NOT NULL,
        [OrderDate] datetime2 NOT NULL,
        [DueDate] datetime2 NULL,
        [FulfillmentMethod] nvarchar(20) NOT NULL,
        [DeliveryAddress] nvarchar(250) NULL,
        [Notes] nvarchar(1000) NULL,
        [Status] nvarchar(30) NOT NULL,
        [PaymentStatus] nvarchar(20) NOT NULL,
        [Subtotal] decimal(18,2) NOT NULL,
        [Discount] decimal(18,2) NOT NULL,
        [TotalAmount] decimal(18,2) NOT NULL,
        [AmountPaid] decimal(18,2) NOT NULL,
        [CompletedAt] datetime2 NULL,
        [RecordedBy] nvarchar(256) NULL,
        [CreatedAt] datetime2 NOT NULL,
        [UpdatedAt] datetime2 NOT NULL,
        CONSTRAINT [PK_PrintOrders] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_PrintOrders_Customers_CustomerId] FOREIGN KEY ([CustomerId]) REFERENCES [Customers] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261119093940_AddPrintOrders'
)
BEGIN
    CREATE TABLE [PrintServices] (
        [Id] int NOT NULL IDENTITY,
        [Name] nvarchar(120) NOT NULL,
        [Category] nvarchar(100) NOT NULL,
        [PricingMethod] nvarchar(20) NOT NULL,
        [UnitLabel] nvarchar(20) NOT NULL,
        [UnitPrice] decimal(18,2) NOT NULL,
        [IsActive] bit NOT NULL,
        CONSTRAINT [PK_PrintServices] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261119093940_AddPrintOrders'
)
BEGIN
    CREATE TABLE [Payments] (
        [Id] int NOT NULL IDENTITY,
        [SyncId] uniqueidentifier NOT NULL,
        [PrintOrderId] int NOT NULL,
        [PaymentDate] datetime2 NOT NULL,
        [Amount] decimal(18,2) NOT NULL,
        [Method] nvarchar(30) NOT NULL,
        [ReferenceNo] nvarchar(100) NULL,
        [ReceivedBy] nvarchar(256) NULL,
        CONSTRAINT [PK_Payments] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Payments_PrintOrders_PrintOrderId] FOREIGN KEY ([PrintOrderId]) REFERENCES [PrintOrders] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261119093940_AddPrintOrders'
)
BEGIN
    CREATE TABLE [PrintOrderItems] (
        [Id] int NOT NULL IDENTITY,
        [PrintOrderId] int NOT NULL,
        [PrintServiceId] int NOT NULL,
        [ServiceName] nvarchar(120) NOT NULL,
        [Specification] nvarchar(500) NULL,
        [Quantity] int NOT NULL,
        [Width] decimal(18,2) NULL,
        [Height] decimal(18,2) NULL,
        [UnitPrice] decimal(18,2) NOT NULL,
        [LineTotal] decimal(18,2) NOT NULL,
        CONSTRAINT [PK_PrintOrderItems] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_PrintOrderItems_PrintOrders_PrintOrderId] FOREIGN KEY ([PrintOrderId]) REFERENCES [PrintOrders] ([Id]) ON DELETE CASCADE,
        CONSTRAINT [FK_PrintOrderItems_PrintServices_PrintServiceId] FOREIGN KEY ([PrintServiceId]) REFERENCES [PrintServices] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261119093940_AddPrintOrders'
)
BEGIN
    CREATE INDEX [IX_Payments_PrintOrderId] ON [Payments] ([PrintOrderId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261119093940_AddPrintOrders'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Payments_SyncId] ON [Payments] ([SyncId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261119093940_AddPrintOrders'
)
BEGIN
    CREATE INDEX [IX_PrintOrderItems_PrintOrderId] ON [PrintOrderItems] ([PrintOrderId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261119093940_AddPrintOrders'
)
BEGIN
    CREATE INDEX [IX_PrintOrderItems_PrintServiceId] ON [PrintOrderItems] ([PrintServiceId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261119093940_AddPrintOrders'
)
BEGIN
    CREATE INDEX [IX_PrintOrders_CustomerId] ON [PrintOrders] ([CustomerId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261119093940_AddPrintOrders'
)
BEGIN
    CREATE UNIQUE INDEX [IX_PrintOrders_OrderNumber] ON [PrintOrders] ([OrderNumber]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261119093940_AddPrintOrders'
)
BEGIN
    CREATE UNIQUE INDEX [IX_PrintOrders_SyncId] ON [PrintOrders] ([SyncId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261119093940_AddPrintOrders'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261119093940_AddPrintOrders', N'10.0.0');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130160914_AddPrintingCrmModules'
)
BEGIN
    ALTER TABLE [Customers] ADD [BranchId] int NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130160914_AddPrintingCrmModules'
)
BEGIN
    ALTER TABLE [Customers] ADD [CustomerCode] nvarchar(30) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130160914_AddPrintingCrmModules'
)
BEGIN
    ALTER TABLE [Customers] ADD [IsActive] bit NOT NULL DEFAULT CAST(0 AS bit);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130160914_AddPrintingCrmModules'
)
BEGIN
    ALTER TABLE [Customers] ADD [LastOrderAt] datetime2 NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130160914_AddPrintingCrmModules'
)
BEGIN
    ALTER TABLE [Customers] ADD [LifetimeValue] decimal(18,2) NOT NULL DEFAULT 0.0;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130160914_AddPrintingCrmModules'
)
BEGIN
    ALTER TABLE [Customers] ADD [SyncId] uniqueidentifier NOT NULL DEFAULT '00000000-0000-0000-0000-000000000000';
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130160914_AddPrintingCrmModules'
)
BEGIN
    ALTER TABLE [Customers] ADD [UpdatedAt] datetime2 NOT NULL DEFAULT '0001-01-01T00:00:00.0000000';
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130160914_AddPrintingCrmModules'
)
BEGIN
    ALTER TABLE [Customers] ADD [Version] int NOT NULL DEFAULT 0;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130160914_AddPrintingCrmModules'
)
BEGIN
    ALTER TABLE [AspNetUsers] ADD [BranchId] int NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130160914_AddPrintingCrmModules'
)
BEGIN
    ALTER TABLE [AspNetUsers] ADD [JobTitle] nvarchar(max) NOT NULL DEFAULT N'';
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130160914_AddPrintingCrmModules'
)
BEGIN
    ALTER TABLE [AspNetUsers] ADD [LastLoginAt] datetime2 NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130160914_AddPrintingCrmModules'
)
BEGIN
    ALTER TABLE [AspNetUsers] ADD [TenantCode] nvarchar(max) NOT NULL DEFAULT N'';
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130160914_AddPrintingCrmModules'
)
BEGIN
    UPDATE Customers
    SET SyncId = NEWID(),
        IsActive = 1,
        LastOrderAt = (SELECT MAX(o.OrderDate) FROM PrintOrders o WHERE o.CustomerId = Customers.Id),
        LifetimeValue = ISNULL((SELECT SUM(o.TotalAmount) FROM PrintOrders o WHERE o.CustomerId = Customers.Id), 0),
        UpdatedAt = GETUTCDATE();
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130160914_AddPrintingCrmModules'
)
BEGIN
    CREATE TABLE [Branches] (
        [Id] int NOT NULL IDENTITY,
        [SyncId] uniqueidentifier NOT NULL,
        [Code] nvarchar(30) NOT NULL,
        [Name] nvarchar(150) NOT NULL,
        [Address] nvarchar(250) NULL,
        [IsActive] bit NOT NULL,
        [UpdatedAt] datetime2 NOT NULL,
        CONSTRAINT [PK_Branches] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130160914_AddPrintingCrmModules'
)
BEGIN
    CREATE TABLE [DashboardGraphDefinitions] (
        [Id] int NOT NULL IDENTITY,
        [GraphCode] nvarchar(10) NOT NULL,
        [Title] nvarchar(200) NOT NULL,
        [ChartType] nvarchar(20) NOT NULL,
        [QueryKey] nvarchar(50) NOT NULL,
        [Description] nvarchar(1000) NOT NULL,
        [BusinessImplication] nvarchar(1000) NOT NULL,
        [IsActive] bit NOT NULL,
        CONSTRAINT [PK_DashboardGraphDefinitions] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130160914_AddPrintingCrmModules'
)
BEGIN
    CREATE TABLE [DashboardKpiSnapshots] (
        [Id] int NOT NULL IDENTITY,
        [SyncId] uniqueidentifier NOT NULL,
        [KpiCode] nvarchar(50) NOT NULL,
        [Title] nvarchar(200) NOT NULL,
        [Value] decimal(18,2) NOT NULL,
        [Target] decimal(18,2) NOT NULL,
        [Period] nvarchar(20) NOT NULL,
        [BranchId] int NULL,
        [DrilldownJson] nvarchar(4000) NULL,
        [ComputedAt] datetime2 NOT NULL,
        CONSTRAINT [PK_DashboardKpiSnapshots] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130160914_AddPrintingCrmModules'
)
BEGIN
    CREATE TABLE [Equipment] (
        [Id] int NOT NULL IDENTITY,
        [SyncId] uniqueidentifier NOT NULL,
        [EquipmentCode] nvarchar(50) NOT NULL,
        [Name] nvarchar(200) NOT NULL,
        [Type] nvarchar(50) NOT NULL,
        [Model] nvarchar(100) NULL,
        [BranchId] int NULL,
        [Status] nvarchar(20) NOT NULL,
        [MeterBlack] bigint NOT NULL,
        [MeterColor] bigint NOT NULL,
        [LastMaintenanceAt] datetime2 NULL,
        [NextMaintenanceDue] datetime2 NULL,
        [UpdatedAt] datetime2 NOT NULL,
        CONSTRAINT [PK_Equipment] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130160914_AddPrintingCrmModules'
)
BEGIN
    CREATE TABLE [InventoryItems] (
        [Id] int NOT NULL IDENTITY,
        [SyncId] uniqueidentifier NOT NULL,
        [ItemCode] nvarchar(50) NOT NULL,
        [Name] nvarchar(200) NOT NULL,
        [Category] nvarchar(50) NOT NULL,
        [Unit] nvarchar(20) NULL,
        [UnitPrice] decimal(18,2) NOT NULL,
        [QuantityOnHand] decimal(18,2) NOT NULL,
        [ReorderLevel] decimal(18,2) NOT NULL,
        [BranchId] int NULL,
        [UpdatedAt] datetime2 NOT NULL,
        [Version] int NOT NULL,
        CONSTRAINT [PK_InventoryItems] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130160914_AddPrintingCrmModules'
)
BEGIN
    CREATE TABLE [Promotions] (
        [Id] int NOT NULL IDENTITY,
        [SyncId] uniqueidentifier NOT NULL,
        [Code] nvarchar(50) NOT NULL,
        [Name] nvarchar(200) NOT NULL,
        [DiscountType] nvarchar(20) NOT NULL,
        [Value] decimal(18,2) NOT NULL,
        [TargetSegment] nvarchar(50) NULL,
        [ValidFrom] datetime2 NOT NULL,
        [ValidTo] datetime2 NOT NULL,
        [IsActive] bit NOT NULL,
        [UpdatedAt] datetime2 NOT NULL,
        CONSTRAINT [PK_Promotions] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130160914_AddPrintingCrmModules'
)
BEGIN
    CREATE TABLE [SyncOutbox] (
        [Id] bigint NOT NULL IDENTITY,
        [SyncId] uniqueidentifier NOT NULL,
        [TenantCode] nvarchar(30) NOT NULL,
        [Entity] nvarchar(100) NOT NULL,
        [EntityKey] int NOT NULL,
        [Operation] nvarchar(20) NOT NULL,
        [PayloadJson] nvarchar(max) NOT NULL,
        [DeviceId] nvarchar(100) NOT NULL,
        [CreatedAt] datetime2 NOT NULL,
        [PushedAt] datetime2 NULL,
        [RetryCount] int NOT NULL,
        [LastError] nvarchar(1000) NULL,
        CONSTRAINT [PK_SyncOutbox] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130160914_AddPrintingCrmModules'
)
BEGIN
    CREATE TABLE [SyncStates] (
        [Id] int NOT NULL IDENTITY,
        [TenantCode] nvarchar(30) NOT NULL,
        [DeviceId] nvarchar(100) NOT NULL,
        [LastWatermarkUtc] datetime2 NOT NULL,
        [LastSyncAt] datetime2 NOT NULL,
        [Status] nvarchar(20) NOT NULL,
        CONSTRAINT [PK_SyncStates] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130160914_AddPrintingCrmModules'
)
BEGIN
    CREATE TABLE [MaintenanceRecords] (
        [Id] int NOT NULL IDENTITY,
        [SyncId] uniqueidentifier NOT NULL,
        [EquipmentId] int NOT NULL,
        [Type] nvarchar(30) NOT NULL,
        [StartedAt] datetime2 NOT NULL,
        [EndedAt] datetime2 NULL,
        [DowntimeMinutes] int NOT NULL,
        [Cost] decimal(18,2) NOT NULL,
        [Technician] nvarchar(150) NULL,
        [Notes] nvarchar(1000) NULL,
        [UpdatedAt] datetime2 NOT NULL,
        CONSTRAINT [PK_MaintenanceRecords] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_MaintenanceRecords_Equipment_EquipmentId] FOREIGN KEY ([EquipmentId]) REFERENCES [Equipment] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130160914_AddPrintingCrmModules'
)
BEGIN
    CREATE TABLE [PrintJobs] (
        [Id] int NOT NULL IDENTITY,
        [SyncId] uniqueidentifier NOT NULL,
        [PrintOrderItemId] int NOT NULL,
        [EquipmentId] int NOT NULL,
        [JobNumber] nvarchar(30) NOT NULL,
        [PaperStock] nvarchar(80) NOT NULL,
        [PaperSize] nvarchar(30) NOT NULL,
        [SheetsUsed] int NOT NULL,
        [Copies] int NOT NULL,
        [InkConsumptionMl] decimal(18,2) NOT NULL,
        [WasteSheets] decimal(18,2) NOT NULL,
        [OperatorUserId] int NULL,
        [StartedAt] datetime2 NOT NULL,
        [CompletedAt] datetime2 NULL,
        [DowntimeMinutes] int NOT NULL,
        [Status] nvarchar(20) NOT NULL,
        [RecordedBy] nvarchar(256) NULL,
        [UpdatedAt] datetime2 NOT NULL,
        [Version] int NOT NULL,
        CONSTRAINT [PK_PrintJobs] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_PrintJobs_Equipment_EquipmentId] FOREIGN KEY ([EquipmentId]) REFERENCES [Equipment] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_PrintJobs_PrintOrderItems_PrintOrderItemId] FOREIGN KEY ([PrintOrderItemId]) REFERENCES [PrintOrderItems] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130160914_AddPrintingCrmModules'
)
BEGIN
    CREATE TABLE [RetentionActions] (
        [Id] int NOT NULL IDENTITY,
        [SyncId] uniqueidentifier NOT NULL,
        [CustomerId] int NOT NULL,
        [PromotionId] int NULL,
        [ActionType] nvarchar(30) NOT NULL,
        [Channel] nvarchar(30) NOT NULL,
        [TriggerType] nvarchar(30) NOT NULL,
        [TriggerKpiCode] nvarchar(50) NOT NULL,
        [BiSnapshotId] int NULL,
        [BiEvidenceJson] nvarchar(4000) NOT NULL,
        [Reason] nvarchar(4000) NOT NULL,
        [Status] nvarchar(20) NOT NULL,
        [CorrelationId] nvarchar(50) NOT NULL,
        [CreatedBy] nvarchar(256) NULL,
        [CreatedAt] datetime2 NOT NULL,
        [SentAt] datetime2 NULL,
        [ConversionOutcome] nvarchar(200) NULL,
        [AuditLogId] int NOT NULL,
        [UpdatedAt] datetime2 NOT NULL,
        CONSTRAINT [PK_RetentionActions] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_RetentionActions_Customers_CustomerId] FOREIGN KEY ([CustomerId]) REFERENCES [Customers] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_RetentionActions_DashboardKpiSnapshots_BiSnapshotId] FOREIGN KEY ([BiSnapshotId]) REFERENCES [DashboardKpiSnapshots] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_RetentionActions_Promotions_PromotionId] FOREIGN KEY ([PromotionId]) REFERENCES [Promotions] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130160914_AddPrintingCrmModules'
)
BEGIN
    CREATE INDEX [IX_Customers_BranchId] ON [Customers] ([BranchId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130160914_AddPrintingCrmModules'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Branches_Code] ON [Branches] ([Code]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130160914_AddPrintingCrmModules'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Branches_SyncId] ON [Branches] ([SyncId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130160914_AddPrintingCrmModules'
)
BEGIN
    CREATE UNIQUE INDEX [IX_DashboardGraphDefinitions_GraphCode] ON [DashboardGraphDefinitions] ([GraphCode]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130160914_AddPrintingCrmModules'
)
BEGIN
    CREATE INDEX [IX_DashboardKpiSnapshots_KpiCode_Period] ON [DashboardKpiSnapshots] ([KpiCode], [Period]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130160914_AddPrintingCrmModules'
)
BEGIN
    CREATE UNIQUE INDEX [IX_DashboardKpiSnapshots_SyncId] ON [DashboardKpiSnapshots] ([SyncId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130160914_AddPrintingCrmModules'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Equipment_EquipmentCode] ON [Equipment] ([EquipmentCode]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130160914_AddPrintingCrmModules'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Equipment_SyncId] ON [Equipment] ([SyncId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130160914_AddPrintingCrmModules'
)
BEGIN
    CREATE UNIQUE INDEX [IX_InventoryItems_ItemCode] ON [InventoryItems] ([ItemCode]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130160914_AddPrintingCrmModules'
)
BEGIN
    CREATE UNIQUE INDEX [IX_InventoryItems_SyncId] ON [InventoryItems] ([SyncId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130160914_AddPrintingCrmModules'
)
BEGIN
    CREATE INDEX [IX_MaintenanceRecords_EquipmentId] ON [MaintenanceRecords] ([EquipmentId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130160914_AddPrintingCrmModules'
)
BEGIN
    CREATE UNIQUE INDEX [IX_MaintenanceRecords_SyncId] ON [MaintenanceRecords] ([SyncId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130160914_AddPrintingCrmModules'
)
BEGIN
    CREATE INDEX [IX_PrintJobs_EquipmentId] ON [PrintJobs] ([EquipmentId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130160914_AddPrintingCrmModules'
)
BEGIN
    CREATE INDEX [IX_PrintJobs_PrintOrderItemId] ON [PrintJobs] ([PrintOrderItemId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130160914_AddPrintingCrmModules'
)
BEGIN
    CREATE UNIQUE INDEX [IX_PrintJobs_SyncId] ON [PrintJobs] ([SyncId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130160914_AddPrintingCrmModules'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Promotions_Code] ON [Promotions] ([Code]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130160914_AddPrintingCrmModules'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Promotions_SyncId] ON [Promotions] ([SyncId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130160914_AddPrintingCrmModules'
)
BEGIN
    CREATE INDEX [IX_RetentionActions_BiSnapshotId] ON [RetentionActions] ([BiSnapshotId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130160914_AddPrintingCrmModules'
)
BEGIN
    CREATE INDEX [IX_RetentionActions_CorrelationId] ON [RetentionActions] ([CorrelationId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130160914_AddPrintingCrmModules'
)
BEGIN
    CREATE INDEX [IX_RetentionActions_CustomerId] ON [RetentionActions] ([CustomerId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130160914_AddPrintingCrmModules'
)
BEGIN
    CREATE INDEX [IX_RetentionActions_PromotionId] ON [RetentionActions] ([PromotionId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130160914_AddPrintingCrmModules'
)
BEGIN
    CREATE UNIQUE INDEX [IX_RetentionActions_SyncId] ON [RetentionActions] ([SyncId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130160914_AddPrintingCrmModules'
)
BEGIN
    CREATE UNIQUE INDEX [IX_SyncOutbox_SyncId] ON [SyncOutbox] ([SyncId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130160914_AddPrintingCrmModules'
)
BEGIN
    CREATE INDEX [IX_SyncOutbox_TenantCode_PushedAt] ON [SyncOutbox] ([TenantCode], [PushedAt]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130160914_AddPrintingCrmModules'
)
BEGIN
    CREATE UNIQUE INDEX [IX_SyncStates_TenantCode_DeviceId] ON [SyncStates] ([TenantCode], [DeviceId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130160914_AddPrintingCrmModules'
)
BEGIN
    ALTER TABLE [Customers] ADD CONSTRAINT [FK_Customers_Branches_BranchId] FOREIGN KEY ([BranchId]) REFERENCES [Branches] ([Id]) ON DELETE NO ACTION;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130160914_AddPrintingCrmModules'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261130160914_AddPrintingCrmModules', N'10.0.0');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202165807_AddRetentionPromotionBiDetails'
)
BEGIN
    IF COL_LENGTH('dbo.[RetentionActions]', N'ExpectedOutcome') IS NULL
    ALTER TABLE [RetentionActions] ADD [ExpectedOutcome] nvarchar(1000) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202165807_AddRetentionPromotionBiDetails'
)
BEGIN
    IF COL_LENGTH('dbo.[RetentionActions]', N'ProblemStatement') IS NULL
    ALTER TABLE [RetentionActions] ADD [ProblemStatement] nvarchar(2000) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202165807_AddRetentionPromotionBiDetails'
)
BEGIN
    IF COL_LENGTH('dbo.[RetentionActions]', N'SolutionStatement') IS NULL
    ALTER TABLE [RetentionActions] ADD [SolutionStatement] nvarchar(2000) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202165807_AddRetentionPromotionBiDetails'
)
BEGIN
    IF COL_LENGTH('dbo.[Promotions]', N'BiEvidenceJson') IS NULL
    ALTER TABLE [Promotions] ADD [BiEvidenceJson] nvarchar(4000) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202165807_AddRetentionPromotionBiDetails'
)
BEGIN
    IF COL_LENGTH('dbo.[Promotions]', N'Problem') IS NULL
    ALTER TABLE [Promotions] ADD [Problem] nvarchar(2000) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202165807_AddRetentionPromotionBiDetails'
)
BEGIN
    IF COL_LENGTH('dbo.[Promotions]', N'ReasonText') IS NULL
    ALTER TABLE [Promotions] ADD [ReasonText] nvarchar(2000) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202165807_AddRetentionPromotionBiDetails'
)
BEGIN
    IF COL_LENGTH('dbo.[Promotions]', N'Solution') IS NULL
    ALTER TABLE [Promotions] ADD [Solution] nvarchar(2000) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202165807_AddRetentionPromotionBiDetails'
)
BEGIN
    IF COL_LENGTH('dbo.[Promotions]', N'TriggerKpiCode') IS NULL
    ALTER TABLE [Promotions] ADD [TriggerKpiCode] nvarchar(50) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202165807_AddRetentionPromotionBiDetails'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261202165807_AddRetentionPromotionBiDetails', N'10.0.0');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210100000_AddCampaignEvidenceGovernance'
)
BEGIN
    ALTER TABLE [Promotions] ADD [BranchId] int NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210100000_AddCampaignEvidenceGovernance'
)
BEGIN
    ALTER TABLE [Promotions] ADD [CampaignScopeKey] nvarchar(80) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210100000_AddCampaignEvidenceGovernance'
)
BEGIN
    ALTER TABLE [Promotions] ADD [BasisType] nvarchar(10) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210100000_AddCampaignEvidenceGovernance'
)
BEGIN
    ALTER TABLE [Promotions] ADD [BasisKey] nvarchar(50) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210100000_AddCampaignEvidenceGovernance'
)
BEGIN
    ALTER TABLE [Promotions] ADD [BasisTitle] nvarchar(200) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210100000_AddCampaignEvidenceGovernance'
)
BEGIN
    ALTER TABLE [Promotions] ADD [BasisDefinitionVersion] int NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210100000_AddCampaignEvidenceGovernance'
)
BEGIN
    ALTER TABLE [Promotions] ADD [BasisMetricSnapshot] nvarchar(max) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210100000_AddCampaignEvidenceGovernance'
)
BEGIN
    ALTER TABLE [Promotions] ADD [BasisFilterJson] nvarchar(max) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210100000_AddCampaignEvidenceGovernance'
)
BEGIN
    ALTER TABLE [Promotions] ADD [BasisEvidenceRowsJson] nvarchar(max) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210100000_AddCampaignEvidenceGovernance'
)
BEGIN
    ALTER TABLE [Promotions] ADD [BasisCapturedAtUtc] datetime2 NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210100000_AddCampaignEvidenceGovernance'
)
BEGIN
    ALTER TABLE [Promotions] ADD [EvidenceStatus] nvarchar(30) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210100000_AddCampaignEvidenceGovernance'
)
BEGIN
    ALTER TABLE [Promotions] ADD [CreatedByUserId] int NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210100000_AddCampaignEvidenceGovernance'
)
BEGIN
    ALTER TABLE [Promotions] ADD [CreatedByName] nvarchar(256) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210100000_AddCampaignEvidenceGovernance'
)
BEGIN
    ALTER TABLE [Promotions] ADD [CreatedByRole] nvarchar(50) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210100000_AddCampaignEvidenceGovernance'
)
BEGIN
    ALTER TABLE [Promotions] ADD [CreatedAtUtc] datetime2 NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210100000_AddCampaignEvidenceGovernance'
)
BEGIN
    ALTER TABLE [Promotions] ADD [ApprovalStatus] nvarchar(30) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210100000_AddCampaignEvidenceGovernance'
)
BEGIN
    ALTER TABLE [Promotions] ADD [ApprovedByUserId] int NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210100000_AddCampaignEvidenceGovernance'
)
BEGIN
    ALTER TABLE [Promotions] ADD [ApprovedByName] nvarchar(256) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210100000_AddCampaignEvidenceGovernance'
)
BEGIN
    ALTER TABLE [Promotions] ADD [ApprovedByRole] nvarchar(50) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210100000_AddCampaignEvidenceGovernance'
)
BEGIN
    ALTER TABLE [Promotions] ADD [ApprovedAtUtc] datetime2 NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210100000_AddCampaignEvidenceGovernance'
)
BEGIN
    ALTER TABLE [Promotions] ADD [ApprovalNotes] nvarchar(2000) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210100000_AddCampaignEvidenceGovernance'
)
BEGIN
    ALTER TABLE [Promotions] ADD [ApprovalSyncStatus] nvarchar(30) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210100000_AddCampaignEvidenceGovernance'
)
BEGIN
    ALTER TABLE [Promotions] ADD [ApprovalOperationId] uniqueidentifier NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210100000_AddCampaignEvidenceGovernance'
)
BEGIN
    ALTER TABLE [Promotions] ADD [ApprovalServerConfirmedAtUtc] datetime2 NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210100000_AddCampaignEvidenceGovernance'
)
BEGIN
    CREATE INDEX [IX_Promotions_BranchId] ON [Promotions] ([BranchId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210100000_AddCampaignEvidenceGovernance'
)
BEGIN
    ALTER TABLE [Promotions] ADD CONSTRAINT [FK_Promotions_Branches_BranchId] FOREIGN KEY ([BranchId]) REFERENCES [Branches] ([Id]) ON DELETE NO ACTION;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210100000_AddCampaignEvidenceGovernance'
)
BEGIN
    ALTER TABLE [RetentionActions] ADD [BranchId] int NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210100000_AddCampaignEvidenceGovernance'
)
BEGIN
    ALTER TABLE [RetentionActions] ADD [CampaignScopeKey] nvarchar(80) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210100000_AddCampaignEvidenceGovernance'
)
BEGIN
    ALTER TABLE [RetentionActions] ADD [BasisType] nvarchar(10) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210100000_AddCampaignEvidenceGovernance'
)
BEGIN
    ALTER TABLE [RetentionActions] ADD [BasisKey] nvarchar(50) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210100000_AddCampaignEvidenceGovernance'
)
BEGIN
    ALTER TABLE [RetentionActions] ADD [BasisTitle] nvarchar(200) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210100000_AddCampaignEvidenceGovernance'
)
BEGIN
    ALTER TABLE [RetentionActions] ADD [BasisDefinitionVersion] int NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210100000_AddCampaignEvidenceGovernance'
)
BEGIN
    ALTER TABLE [RetentionActions] ADD [BasisMetricSnapshot] nvarchar(max) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210100000_AddCampaignEvidenceGovernance'
)
BEGIN
    ALTER TABLE [RetentionActions] ADD [BasisFilterJson] nvarchar(max) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210100000_AddCampaignEvidenceGovernance'
)
BEGIN
    ALTER TABLE [RetentionActions] ADD [BasisEvidenceRowsJson] nvarchar(max) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210100000_AddCampaignEvidenceGovernance'
)
BEGIN
    ALTER TABLE [RetentionActions] ADD [BasisCapturedAtUtc] datetime2 NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210100000_AddCampaignEvidenceGovernance'
)
BEGIN
    ALTER TABLE [RetentionActions] ADD [EvidenceStatus] nvarchar(30) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210100000_AddCampaignEvidenceGovernance'
)
BEGIN
    ALTER TABLE [RetentionActions] ADD [CreatedByUserId] int NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210100000_AddCampaignEvidenceGovernance'
)
BEGIN
    ALTER TABLE [RetentionActions] ADD [CreatedByName] nvarchar(256) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210100000_AddCampaignEvidenceGovernance'
)
BEGIN
    ALTER TABLE [RetentionActions] ADD [CreatedByRole] nvarchar(50) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210100000_AddCampaignEvidenceGovernance'
)
BEGIN
    ALTER TABLE [RetentionActions] ADD [CreatedAtUtc] datetime2 NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210100000_AddCampaignEvidenceGovernance'
)
BEGIN
    ALTER TABLE [RetentionActions] ADD [ApprovalStatus] nvarchar(30) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210100000_AddCampaignEvidenceGovernance'
)
BEGIN
    ALTER TABLE [RetentionActions] ADD [ApprovedByUserId] int NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210100000_AddCampaignEvidenceGovernance'
)
BEGIN
    ALTER TABLE [RetentionActions] ADD [ApprovedByName] nvarchar(256) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210100000_AddCampaignEvidenceGovernance'
)
BEGIN
    ALTER TABLE [RetentionActions] ADD [ApprovedByRole] nvarchar(50) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210100000_AddCampaignEvidenceGovernance'
)
BEGIN
    ALTER TABLE [RetentionActions] ADD [ApprovedAtUtc] datetime2 NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210100000_AddCampaignEvidenceGovernance'
)
BEGIN
    ALTER TABLE [RetentionActions] ADD [ApprovalNotes] nvarchar(2000) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210100000_AddCampaignEvidenceGovernance'
)
BEGIN
    ALTER TABLE [RetentionActions] ADD [ApprovalSyncStatus] nvarchar(30) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210100000_AddCampaignEvidenceGovernance'
)
BEGIN
    ALTER TABLE [RetentionActions] ADD [ApprovalOperationId] uniqueidentifier NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210100000_AddCampaignEvidenceGovernance'
)
BEGIN
    ALTER TABLE [RetentionActions] ADD [ApprovalServerConfirmedAtUtc] datetime2 NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210100000_AddCampaignEvidenceGovernance'
)
BEGIN
    ALTER TABLE [RetentionActions] ADD [StartDate] datetime2 NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210100000_AddCampaignEvidenceGovernance'
)
BEGIN
    ALTER TABLE [RetentionActions] ADD [EndDate] datetime2 NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210100000_AddCampaignEvidenceGovernance'
)
BEGIN
    CREATE INDEX [IX_RetentionActions_BranchId] ON [RetentionActions] ([BranchId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210100000_AddCampaignEvidenceGovernance'
)
BEGIN
    ALTER TABLE [RetentionActions] ADD CONSTRAINT [FK_RetentionActions_Branches_BranchId] FOREIGN KEY ([BranchId]) REFERENCES [Branches] ([Id]) ON DELETE NO ACTION;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210100000_AddCampaignEvidenceGovernance'
)
BEGIN
    UPDATE [Promotions] SET [EvidenceStatus] = 'LegacyUnverified', [ApprovalStatus] = 'Draft', [ApprovalSyncStatus] = 'NotSubmitted'
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210100000_AddCampaignEvidenceGovernance'
)
BEGIN
    UPDATE [RetentionActions] SET [EvidenceStatus] = 'LegacyUnverified', [ApprovalStatus] = 'Draft', [ApprovalSyncStatus] = 'NotSubmitted'
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210100000_AddCampaignEvidenceGovernance'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261210100000_AddCampaignEvidenceGovernance', N'10.0.0');
END;

COMMIT;
GO

