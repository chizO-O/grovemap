-- Optional tenant migration 001. Review the target and back up before running.
SET XACT_ABORT ON;
BEGIN TRANSACTION;
IF OBJECT_ID('dbo.PrintOrders','U') IS NULL THROW 51000,'Select an iMPrints tenant database',1;
IF OBJECT_ID('dbo.DeliveryEvents','U') IS NULL
CREATE TABLE dbo.DeliveryEvents(
 Id int IDENTITY PRIMARY KEY, OrderId int UNIQUE NOT NULL REFERENCES dbo.PrintOrders(Id),
 ConfirmedDate date NOT NULL, PromisedDate date NOT NULL, DeliveredDate date NULL,
 CHECK (PromisedDate>=ConfirmedDate AND DeliveredDate>=ConfirmedDate));
IF OBJECT_ID('dbo.Quotations','U') IS NULL
BEGIN
 CREATE TABLE dbo.Quotations(Id int IDENTITY PRIMARY KEY, CustomerId int NOT NULL REFERENCES dbo.Customers(Id),
 Issued date NOT NULL, SyncId uniqueidentifier NOT NULL UNIQUE, Discount decimal(18,2) NOT NULL CHECK(Discount>=0),
 Ship bit NOT NULL, DeliveryAddress nvarchar(250) NOT NULL, Notes nvarchar(1000) NOT NULL, Amount decimal(18,2) NOT NULL CHECK(Amount>=0), OrderId int NULL REFERENCES dbo.PrintOrders(Id));
 CREATE INDEX IX_QuoteCustomer ON dbo.Quotations(CustomerId,Issued);
 CREATE UNIQUE INDEX UX_QuoteOrder ON dbo.Quotations(OrderId) WHERE OrderId IS NOT NULL;
END;
IF OBJECT_ID('dbo.QuotationItems','U') IS NULL
BEGIN
 CREATE TABLE dbo.QuotationItems(Id int IDENTITY PRIMARY KEY, QuotationId int NOT NULL REFERENCES dbo.Quotations(Id),
 PrintServiceId int NOT NULL REFERENCES dbo.PrintServices(Id), Specification nvarchar(1000) NOT NULL,
 Quantity int NOT NULL CHECK(Quantity>0), Width decimal(18,4) NULL, Height decimal(18,4) NULL, UnitPrice decimal(18,2) NOT NULL);
 CREATE INDEX IX_QLineParent ON dbo.QuotationItems(QuotationId);
 CREATE INDEX IX_QLineService ON dbo.QuotationItems(PrintServiceId);
END;
IF OBJECT_ID('dbo.PromotionAudience','U') IS NULL
BEGIN
 CREATE TABLE dbo.PromotionAudience(Id int IDENTITY PRIMARY KEY, PromotionId int NOT NULL REFERENCES dbo.Promotions(Id),
 CustomerId int NOT NULL REFERENCES dbo.Customers(Id), Redeemed date NULL, UNIQUE(PromotionId,CustomerId));
 CREATE INDEX IX_AudienceCustomer ON dbo.PromotionAudience(CustomerId);
END;
IF OBJECT_ID('dbo.CampaignInvestment','U') IS NULL
BEGIN
 CREATE TABLE dbo.CampaignInvestment(Id int IDENTITY PRIMARY KEY,
 PromotionId int NULL REFERENCES dbo.Promotions(Id), RetentionActionId int NULL REFERENCES dbo.RetentionActions(Id),
 Spend decimal(18,2) NOT NULL CHECK(Spend>0), ContributionMargin decimal(6,5) NOT NULL CHECK(ContributionMargin BETWEEN 0 AND 1),
 CHECK((PromotionId IS NULL AND RetentionActionId IS NOT NULL) OR (PromotionId IS NOT NULL AND RetentionActionId IS NULL)));
 CREATE UNIQUE INDEX UX_CampaignPromotion ON dbo.CampaignInvestment(PromotionId) WHERE PromotionId IS NOT NULL;
 CREATE UNIQUE INDEX UX_CampaignRetention ON dbo.CampaignInvestment(RetentionActionId) WHERE RetentionActionId IS NOT NULL;
END;
COMMIT;
