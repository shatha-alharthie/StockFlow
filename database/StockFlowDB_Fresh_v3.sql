-- Non-destructive. Run only after the old development database has been backed up and removed if desired.
USE master;
GO
IF DB_ID(N'StockFlowDB') IS NULL CREATE DATABASE StockFlowDB;
GO
USE StockFlowDB;
GO
SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
SET ANSI_PADDING ON;
SET ANSI_WARNINGS ON;
SET CONCAT_NULL_YIELDS_NULL ON;
SET ARITHABORT ON;
SET NUMERIC_ROUNDABORT OFF;
SET XACT_ABORT ON;
GO
IF OBJECT_ID(N'dbo.Cities',N'U') IS NOT NULL
    THROW 50000, 'Schema already exists. Use versioned migrations; do not rerun installation.', 1;
GO
CREATE SCHEMA api AUTHORIZATION dbo;
GO
CREATE SEQUENCE dbo.Seq_Warehouses_PublicID AS int START WITH 100000 INCREMENT BY 1 MINVALUE 100000 MAXVALUE 999999 NO CYCLE NO CACHE;
CREATE SEQUENCE dbo.Seq_Products_PublicID AS int START WITH 100000 INCREMENT BY 1 MINVALUE 100000 MAXVALUE 999999 NO CYCLE NO CACHE;
CREATE SEQUENCE dbo.Seq_Inventory_PublicID AS int START WITH 100000 INCREMENT BY 1 MINVALUE 100000 MAXVALUE 999999 NO CYCLE NO CACHE;
CREATE SEQUENCE dbo.Seq_Users_PublicID AS int START WITH 100000000 INCREMENT BY 1 MINVALUE 100000000 MAXVALUE 999999999 NO CYCLE NO CACHE;
CREATE SEQUENCE dbo.Seq_Reservations_PublicID AS int START WITH 100000 INCREMENT BY 1 MINVALUE 100000 MAXVALUE 999999 NO CYCLE NO CACHE;
CREATE SEQUENCE dbo.Seq_Transfers_PublicID AS int START WITH 100000 INCREMENT BY 1 MINVALUE 100000 MAXVALUE 999999 NO CYCLE NO CACHE;
CREATE SEQUENCE dbo.Seq_InventoryMovements_PublicID AS int START WITH 100000000 INCREMENT BY 1 MINVALUE 100000000 MAXVALUE 999999999 NO CYCLE NO CACHE;
GO
CREATE TABLE dbo.Cities (
 CityID int IDENTITY PRIMARY KEY, Code varchar(12) NOT NULL UNIQUE, Name nvarchar(150) NOT NULL,
 CHECK (LEN(Code)>0 AND LEN(Name)>0)
);
CREATE TABLE dbo.Warehouses (
 WarehouseID int IDENTITY PRIMARY KEY, PublicID varchar(6) NOT NULL UNIQUE DEFAULT (CONVERT(varchar(6), NEXT VALUE FOR dbo.Seq_Warehouses_PublicID)),
 CONSTRAINT CK_Warehouses_PublicID CHECK (DATALENGTH(PublicID)=6 AND PublicID COLLATE Latin1_General_100_BIN2 NOT LIKE '%[^0-9]%'),
 Code varchar(30) NOT NULL UNIQUE, Name nvarchar(150) NOT NULL, CityID int NOT NULL REFERENCES dbo.Cities(CityID),
 Address nvarchar(500) NOT NULL, CapacityM2 decimal(12,2) NULL, IsActive bit NOT NULL DEFAULT 1,
 CHECK (LEN(Code)>0 AND LEN(Name)>0 AND LEN(Address)>0), CHECK (CapacityM2 IS NULL OR CapacityM2>0)
);
CREATE TABLE dbo.Products (
 ProductID int IDENTITY PRIMARY KEY, PublicID varchar(6) NOT NULL UNIQUE DEFAULT (CONVERT(varchar(6), NEXT VALUE FOR dbo.Seq_Products_PublicID)),
 CONSTRAINT CK_Products_PublicID CHECK (DATALENGTH(PublicID)=6 AND PublicID COLLATE Latin1_General_100_BIN2 NOT LIKE '%[^0-9]%'),
 SKU varchar(50) NOT NULL UNIQUE, Name nvarchar(150) NOT NULL, Description nvarchar(500) NULL, IsActive bit NOT NULL DEFAULT 1,
 CHECK (LEN(SKU)>0 AND LEN(Name)>0)
);
CREATE TABLE dbo.Inventory (
 InventoryID int IDENTITY PRIMARY KEY, PublicID varchar(6) NOT NULL UNIQUE DEFAULT (CONVERT(varchar(6), NEXT VALUE FOR dbo.Seq_Inventory_PublicID)),
 CONSTRAINT CK_Inventory_PublicID CHECK (DATALENGTH(PublicID)=6 AND PublicID COLLATE Latin1_General_100_BIN2 NOT LIKE '%[^0-9]%'),
 ProductID int NOT NULL REFERENCES dbo.Products(ProductID), WarehouseID int NOT NULL REFERENCES dbo.Warehouses(WarehouseID),
 OnHandQuantity int NOT NULL DEFAULT 0, ReservedQuantity int NOT NULL DEFAULT 0, IsDeleted bit NOT NULL DEFAULT 0,
 AvailableQuantity AS (OnHandQuantity-ReservedQuantity),
 CONSTRAINT CK_Inventory_Quantities CHECK (OnHandQuantity>=0 AND ReservedQuantity>=0 AND ReservedQuantity<=OnHandQuantity),
 CONSTRAINT CK_Inventory_Deletion CHECK (IsDeleted=0 OR (OnHandQuantity=0 AND ReservedQuantity=0))
);
CREATE UNIQUE INDEX UX_Inventory_Active ON dbo.Inventory(ProductID,WarehouseID) WHERE IsDeleted=0;
CREATE TABLE dbo.Roles (RoleID int IDENTITY PRIMARY KEY, Name varchar(30) NOT NULL UNIQUE,
 CHECK (Name IN ('InventoryManager','Operator','Viewer')));
INSERT dbo.Roles(Name) VALUES ('InventoryManager'),('Operator'),('Viewer');
CREATE TABLE dbo.Users (
 UserID int IDENTITY PRIMARY KEY, PublicID varchar(9) NOT NULL UNIQUE DEFAULT (CONVERT(varchar(9), NEXT VALUE FOR dbo.Seq_Users_PublicID)),
 CONSTRAINT CK_Users_PublicID CHECK (DATALENGTH(PublicID)=9 AND PublicID COLLATE Latin1_General_100_BIN2 NOT LIKE '%[^0-9]%'),
 Name nvarchar(150) NOT NULL, Username nvarchar(100) NOT NULL UNIQUE, PasswordHash varchar(255) NOT NULL,
 RoleID int NOT NULL REFERENCES dbo.Roles(RoleID), IsActive bit NOT NULL DEFAULT 1,
 CHECK (LEN(Name)>0 AND LEN(Username)>0 AND LEN(PasswordHash)>0)
);
CREATE TABLE dbo.UserWarehouses (
 UserID int NOT NULL REFERENCES dbo.Users(UserID), WarehouseID int NOT NULL REFERENCES dbo.Warehouses(WarehouseID),
 PRIMARY KEY(UserID,WarehouseID)
);
CREATE TABLE dbo.Reservations (
 ReservationID int IDENTITY PRIMARY KEY, PublicID varchar(6) NOT NULL UNIQUE DEFAULT (CONVERT(varchar(6), NEXT VALUE FOR dbo.Seq_Reservations_PublicID)),
 CONSTRAINT CK_Reservations_PublicID CHECK (DATALENGTH(PublicID)=6 AND PublicID COLLATE Latin1_General_100_BIN2 NOT LIKE '%[^0-9]%'),
 InventoryID int NOT NULL REFERENCES dbo.Inventory(InventoryID), RequestingWarehouseID int NULL REFERENCES dbo.Warehouses(WarehouseID),
 OrderReference varchar(64) NOT NULL, RequestReference varchar(64) COLLATE Latin1_General_100_BIN2 NOT NULL UNIQUE, Quantity int NOT NULL CHECK (Quantity>0),
 ReservedBy int NOT NULL REFERENCES dbo.Users(UserID), Status varchar(12) NOT NULL DEFAULT 'Reserved', CreatedAt datetime2(3) NOT NULL DEFAULT SYSUTCDATETIME(),
 ResolvedAt datetime2(3) NULL, ResolvedBy int NULL REFERENCES dbo.Users(UserID),
 CHECK (LEN(OrderReference)>0 AND LEN(RequestReference)>0),
 CHECK ((Status='Reserved' AND ResolvedAt IS NULL AND ResolvedBy IS NULL) OR (Status IN ('Fulfilled','Cancelled') AND ResolvedAt IS NOT NULL AND ResolvedBy IS NOT NULL AND ResolvedAt>=CreatedAt))
);
CREATE TABLE dbo.Transfers (
 TransferID int IDENTITY PRIMARY KEY, PublicID varchar(6) NOT NULL UNIQUE DEFAULT (CONVERT(varchar(6), NEXT VALUE FOR dbo.Seq_Transfers_PublicID)),
 CONSTRAINT CK_Transfers_PublicID CHECK (DATALENGTH(PublicID)=6 AND PublicID COLLATE Latin1_General_100_BIN2 NOT LIKE '%[^0-9]%'),
 SourceWarehouseID int NOT NULL REFERENCES dbo.Warehouses(WarehouseID), DestinationWarehouseID int NOT NULL REFERENCES dbo.Warehouses(WarehouseID),
 Status varchar(20) NOT NULL DEFAULT 'Draft', CreatedBy int NOT NULL REFERENCES dbo.Users(UserID), CreatedAt datetime2(3) NOT NULL DEFAULT SYSUTCDATETIME(),
 SentBy int NULL REFERENCES dbo.Users(UserID), SentAt datetime2(3) NULL, ReceivedBy int NULL REFERENCES dbo.Users(UserID), ReceivedAt datetime2(3) NULL,
 CHECK (SourceWarehouseID<>DestinationWarehouseID),
 CHECK ((Status IN ('Draft','Cancelled') AND SentBy IS NULL AND SentAt IS NULL AND ReceivedBy IS NULL AND ReceivedAt IS NULL) OR
 (Status IN ('InTransit','PartiallyReceived') AND SentBy IS NOT NULL AND SentAt>=CreatedAt AND SentAt IS NOT NULL AND ReceivedBy IS NULL AND ReceivedAt IS NULL) OR
 (Status='Received' AND SentBy IS NOT NULL AND SentAt IS NOT NULL AND SentAt>=CreatedAt AND ReceivedBy IS NOT NULL AND ReceivedAt IS NOT NULL AND ReceivedAt>=SentAt))
);
CREATE TABLE dbo.TransferItems (
 TransferItemID int IDENTITY PRIMARY KEY, TransferID int NOT NULL REFERENCES dbo.Transfers(TransferID), ProductID int NOT NULL REFERENCES dbo.Products(ProductID),
 SentQuantity int NOT NULL CHECK (SentQuantity>0), ReceivedQuantity int NOT NULL DEFAULT 0,
 UNIQUE(TransferID,ProductID), CHECK (ReceivedQuantity>=0 AND ReceivedQuantity<=SentQuantity)
);
CREATE TABLE dbo.InventoryMovements (
 MovementID bigint IDENTITY PRIMARY KEY, PublicID varchar(9) NOT NULL UNIQUE DEFAULT (CONVERT(varchar(9), NEXT VALUE FOR dbo.Seq_InventoryMovements_PublicID)),
 CONSTRAINT CK_InventoryMovements_PublicID CHECK (DATALENGTH(PublicID)=9 AND PublicID COLLATE Latin1_General_100_BIN2 NOT LIKE '%[^0-9]%'),
 InventoryID int NOT NULL REFERENCES dbo.Inventory(InventoryID), MovementType varchar(10) NOT NULL CHECK (MovementType IN ('Inbound','Outbound')),
 Quantity int NOT NULL CHECK (Quantity>0), ActorID int NOT NULL REFERENCES dbo.Users(UserID),
 ReservationID int NULL REFERENCES dbo.Reservations(ReservationID), TransferItemID int NULL REFERENCES dbo.TransferItems(TransferItemID),
 OperationReference varchar(64) COLLATE Latin1_General_100_BIN2 NOT NULL, Reason nvarchar(500) NOT NULL, CreatedAt datetime2(3) NOT NULL DEFAULT SYSUTCDATETIME(),
 CHECK (ReservationID IS NULL OR TransferItemID IS NULL), CHECK (LEN(OperationReference)>0 AND LEN(Reason)>0),
 CHECK (ReservationID IS NULL OR MovementType='Outbound')
);
CREATE UNIQUE INDEX UX_Movement_Reservation ON dbo.InventoryMovements(ReservationID) WHERE ReservationID IS NOT NULL;
CREATE UNIQUE INDEX UX_Movement_OperationLine ON dbo.InventoryMovements(OperationReference,InventoryID,MovementType);
CREATE TABLE dbo.RefreshTokens (
 TokenID bigint IDENTITY PRIMARY KEY, UserID int NOT NULL REFERENCES dbo.Users(UserID), TokenHash char(64) COLLATE Latin1_General_100_BIN2 NOT NULL UNIQUE,
 SessionID uniqueidentifier NOT NULL CONSTRAINT DF_RefreshTokens_SessionID DEFAULT NEWID(),
 CreatedAt datetime2(3) NOT NULL DEFAULT SYSUTCDATETIME(), ExpiresAt datetime2(3) NOT NULL, RevokedAt datetime2(3) NULL, RotatedAt datetime2(3) NULL,
 CONSTRAINT CK_RefreshTokens_Rotation CHECK (RotatedAt IS NULL OR (RevokedAt IS NOT NULL AND RotatedAt=RevokedAt)),
 CHECK (TokenHash NOT LIKE '%[^0-9a-f]%' AND LEN(TokenHash)=64), CHECK (ExpiresAt>CreatedAt AND (RevokedAt IS NULL OR RevokedAt>=CreatedAt))
);
CREATE TABLE dbo.AuditLogs (
 AuditLogID bigint IDENTITY PRIMARY KEY, ActorID int NOT NULL REFERENCES dbo.Users(UserID), EntityType varchar(40) NOT NULL, EntityID bigint NOT NULL,
 Action varchar(40) NOT NULL, OldValues nvarchar(max) NULL, NewValues nvarchar(max) NULL, CreatedAt datetime2(3) NOT NULL DEFAULT SYSUTCDATETIME(),
 -- Extra columns: durable idempotency record; no separate 14th table needed.
 OperationReference varchar(64) COLLATE Latin1_General_100_BIN2 NULL, RequestHash binary(32) NULL, ResultPublicID varchar(12) NULL,
 CHECK (OldValues IS NULL OR ISJSON(OldValues)=1), CHECK (NewValues IS NULL OR ISJSON(NewValues)=1),
 CHECK ((OperationReference IS NULL AND RequestHash IS NULL) OR (OperationReference IS NOT NULL AND LEN(OperationReference)>0 AND RequestHash IS NOT NULL))
);
CREATE UNIQUE INDEX UX_Audit_Operation ON dbo.AuditLogs(OperationReference) WHERE OperationReference IS NOT NULL;
CREATE INDEX IX_Warehouses_City ON dbo.Warehouses(CityID);
CREATE INDEX IX_Inventory_Warehouse ON dbo.Inventory(WarehouseID,ProductID) INCLUDE(OnHandQuantity,ReservedQuantity) WHERE IsDeleted=0;
CREATE INDEX IX_UserWarehouses_Warehouse ON dbo.UserWarehouses(WarehouseID,UserID);
CREATE INDEX IX_Movements_InventoryDate ON dbo.InventoryMovements(InventoryID,CreatedAt DESC,MovementID DESC);
CREATE INDEX IX_Movements_Transfer ON dbo.InventoryMovements(TransferItemID) WHERE TransferItemID IS NOT NULL;
CREATE INDEX IX_Reservations_InventoryStatus ON dbo.Reservations(InventoryID,Status);
CREATE INDEX IX_Transfers_SourceStatus ON dbo.Transfers(SourceWarehouseID,Status);
CREATE INDEX IX_Transfers_DestinationStatus ON dbo.Transfers(DestinationWarehouseID,Status);
CREATE INDEX IX_TransferItems_Product ON dbo.TransferItems(ProductID,TransferID);
CREATE INDEX IX_RefreshTokens_User ON dbo.RefreshTokens(UserID,RevokedAt,ExpiresAt);
CREATE INDEX IX_RefreshTokens_Session ON dbo.RefreshTokens(UserID,SessionID,RevokedAt);
CREATE INDEX IX_Audit_EntityDate ON dbo.AuditLogs(EntityType,EntityID,CreatedAt DESC);
GO
CREATE VIEW dbo.vInventory AS
SELECT i.PublicID InventoryPublicID,p.PublicID ProductPublicID,p.SKU,p.Name ProductName,w.PublicID WarehousePublicID,w.Name WarehouseName,
 i.OnHandQuantity,i.ReservedQuantity,i.AvailableQuantity,p.IsActive ProductIsActive,w.IsActive WarehouseIsActive
FROM dbo.Inventory i JOIN dbo.Products p ON p.ProductID=i.ProductID JOIN dbo.Warehouses w ON w.WarehouseID=i.WarehouseID WHERE i.IsDeleted=0;
GO
CREATE TRIGGER dbo.TR_InventoryMovements_Immutable ON dbo.InventoryMovements AFTER UPDATE, DELETE AS
BEGIN
 SET NOCOUNT ON;
 IF EXISTS (SELECT 1 FROM deleted) THROW 51001, 'Inventory movements are append-only.', 1;
END;
GO
CREATE TRIGGER dbo.TR_AuditLogs_Immutable ON dbo.AuditLogs AFTER UPDATE, DELETE AS
BEGIN
 SET NOCOUNT ON;
 IF EXISTS (SELECT 1 FROM deleted) THROW 51002, 'Audit logs are append-only.', 1;
END;
GO
/* Private helpers. Only api schema is granted to the application principal. */
CREATE PROCEDURE dbo.SP_Actor_Resolve @ActorPublicID varchar(32), @Write bit, @ManagerOnly bit, @ActorID int OUTPUT
AS
BEGIN
 SET NOCOUNT ON;
 DECLARE @Role varchar(30);
 SELECT @ActorID=u.UserID,@Role=r.Name FROM dbo.Users u WITH(HOLDLOCK) JOIN dbo.Roles r ON r.RoleID=u.RoleID WHERE u.PublicID=@ActorPublicID AND u.IsActive=1;
 IF @ActorID IS NULL OR (@Write=1 AND @Role='Viewer') OR (@ManagerOnly=1 AND @Role<>'InventoryManager') THROW 50001,'Access denied.',1;
END;
GO
CREATE PROCEDURE dbo.SP_Warehouse_Authorize @ActorID int,@WarehouseID int
AS
BEGIN
 SET NOCOUNT ON;
 IF @WarehouseID IS NULL OR NOT EXISTS(SELECT 1 FROM dbo.Users u JOIN dbo.Roles r ON r.RoleID=u.RoleID WHERE u.UserID=@ActorID AND (r.Name IN ('InventoryManager','Viewer') OR EXISTS(SELECT 1 FROM dbo.UserWarehouses uw WITH(HOLDLOCK) WHERE uw.UserID=@ActorID AND uw.WarehouseID=@WarehouseID))) THROW 50001,'Warehouse access denied.',1;
END;
GO
CREATE PROCEDURE dbo.SP_Operation_Begin @ActorID int,@Action varchar(40),@Reference varchar(64),@Hash binary(32),@Replayed bit OUTPUT,@Result varchar(32) OUTPUT
AS
BEGIN
 SET NOCOUNT ON;
 IF NULLIF(LTRIM(RTRIM(@Reference)),'') IS NULL OR @Hash IS NULL THROW 50002,'Operation reference is required.',1;
 DECLARE @Lock int,@Resource nvarchar(255)=N'SF:operation:'+RTRIM(@Reference),@StoredActor int,@StoredAction varchar(40),@StoredHash binary(32),@EntityID bigint,@W int,@Requester int;
 EXEC @Lock=sys.sp_getapplock @Resource=@Resource,@LockMode='Exclusive',@LockOwner='Transaction',@LockTimeout=10000;
 IF @Lock<0 THROW 50003,'Operation lock timeout; retry.',1;
 SELECT @StoredActor=ActorID,@StoredAction=Action,@StoredHash=RequestHash,@Result=ResultPublicID,@EntityID=EntityID FROM dbo.AuditLogs WHERE OperationReference=@Reference;
 SET @Replayed=0;
 IF @StoredActor IS NOT NULL
 BEGIN
  IF @StoredActor<>@ActorID OR @StoredAction<>@Action OR @StoredHash<>@Hash THROW 50004,'Operation reference already used with different payload.',1;
  -- Reauthorize historical results against current membership, even after soft deletion.
  IF @Action='MoveStock'
   SELECT @W=i.WarehouseID FROM dbo.InventoryMovements m JOIN dbo.Inventory i ON i.InventoryID=m.InventoryID WHERE m.MovementID=@EntityID;
  ELSE IF @Action IN ('Reserve','ResolveReservation')
   SELECT @W=i.WarehouseID,@Requester=r.RequestingWarehouseID FROM dbo.Reservations r JOIN dbo.Inventory i ON i.InventoryID=r.InventoryID WHERE r.ReservationID=@EntityID;
  ELSE IF @Action='ReceiveTransfer'
   SELECT @W=DestinationWarehouseID FROM dbo.Transfers WHERE TransferID=@EntityID;
  ELSE IF @Action IN ('CreateTransfer','SendTransfer','CancelTransfer')
   SELECT @W=SourceWarehouseID FROM dbo.Transfers WHERE TransferID=@EntityID;
  ELSE IF @Action='DeleteInventory'
   SELECT @W=WarehouseID FROM dbo.Inventory WHERE InventoryID=@EntityID;
  IF @Action IN ('MoveStock','Reserve','ResolveReservation','ReceiveTransfer','CreateTransfer','SendTransfer','CancelTransfer','DeleteInventory')
   EXEC dbo.SP_Warehouse_Authorize @ActorID,@W;
  IF @Action='Reserve' AND @Requester IS NOT NULL
   EXEC dbo.SP_Warehouse_Authorize @ActorID,@Requester;
  SET @Replayed=1;
 END;
END;
GO
CREATE PROCEDURE dbo.SP_Operation_End @ActorID int,@EntityType varchar(40),@EntityID bigint,@Action varchar(40),@Reference varchar(64),@Hash binary(32),@Result varchar(32),@NewValues nvarchar(max)=NULL,@OldValues nvarchar(max)=NULL
AS
BEGIN
 SET NOCOUNT ON;
 INSERT dbo.AuditLogs(ActorID,EntityType,EntityID,Action,OperationReference,RequestHash,ResultPublicID,NewValues,OldValues)
 VALUES(@ActorID,@EntityType,@EntityID,@Action,@Reference,@Hash,@Result,@NewValues,@OldValues);
END;
GO
/* Serialize balance creation/updates for a product+warehouse, not the entire warehouse/table. */
CREATE PROCEDURE dbo.SP_Inventory_Lock @ProductID int,@WarehouseID int,@Create bit,@InventoryID int OUTPUT
AS
BEGIN
 SET NOCOUNT ON;
 DECLARE @Lock int,@Resource nvarchar(255)=CONCAT('SF:balance:',@ProductID,':',@WarehouseID);
 EXEC @Lock=sys.sp_getapplock @Resource=@Resource,@LockMode='Exclusive',@LockOwner='Transaction',@LockTimeout=10000;
 IF @Lock<0 THROW 50003,'Balance lock timeout; retry.',1;
 IF NOT EXISTS(SELECT 1 FROM dbo.Products WITH(HOLDLOCK) WHERE ProductID=@ProductID AND IsActive=1) OR NOT EXISTS(SELECT 1 FROM dbo.Warehouses WITH(HOLDLOCK) WHERE WarehouseID=@WarehouseID AND IsActive=1) THROW 50005,'Inactive or missing product/warehouse.',1;
 SET @InventoryID=NULL;
 SELECT @InventoryID=InventoryID FROM dbo.Inventory WITH(UPDLOCK) WHERE ProductID=@ProductID AND WarehouseID=@WarehouseID AND IsDeleted=0;
 IF @InventoryID IS NULL AND @Create=1
 BEGIN INSERT dbo.Inventory(ProductID,WarehouseID) VALUES(@ProductID,@WarehouseID); SET @InventoryID=CONVERT(int,SCOPE_IDENTITY()); END;
 IF @InventoryID IS NULL THROW 50006,'Active inventory not found.',1;
END;
GO
CREATE PROCEDURE api.SP_Inventory_Move @ActorPublicID varchar(32), @OperationReference varchar(64), @WarehousePublicID varchar(32), @ProductPublicID varchar(32), @MovementType varchar(10), @Quantity int, @Reason nvarchar(500)
AS
BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 IF @@TRANCOUNT<>0 THROW 50009,'Call without an ambient transaction.',1;
 BEGIN TRY
  BEGIN TRAN;
  DECLARE @ActorID int;
  EXEC dbo.SP_Actor_Resolve @ActorPublicID,1,0,@ActorID OUTPUT;
  DECLARE @Payload nvarchar(max)=(SELECT @WarehousePublicID AS Warehouse,@ProductPublicID AS Product,@MovementType AS MovementType,@Quantity AS Quantity,@Reason AS Reason FOR JSON PATH,WITHOUT_ARRAY_WRAPPER,INCLUDE_NULL_VALUES),@Hash binary(32),@Replay bit,@Result varchar(32);
  SET @Hash=HASHBYTES('SHA2_256',@Payload);
  EXEC dbo.SP_Operation_Begin @ActorID,'MoveStock',@OperationReference,@Hash,@Replay OUTPUT,@Result OUTPUT;
  IF @Replay=1 BEGIN COMMIT; SELECT @Result AS PublicID,CAST(1 AS bit) AS Replayed; RETURN; END;
  IF @Quantity IS NULL OR @Quantity<=0 OR @MovementType IS NULL OR @MovementType NOT IN ('Inbound','Outbound') OR NULLIF(LTRIM(RTRIM(@Reason)),'') IS NULL THROW 50002,'Invalid movement.',1;
  DECLARE @W int=(SELECT WarehouseID FROM dbo.Warehouses WHERE PublicID=@WarehousePublicID),@P int=(SELECT ProductID FROM dbo.Products WHERE PublicID=@ProductPublicID),@I int,@Create bit=0,@M bigint,@Old nvarchar(max),@New nvarchar(max);
  IF @W IS NULL OR @P IS NULL THROW 50006,'Product or warehouse not found.',1;
  EXEC dbo.SP_Warehouse_Authorize @ActorID,@W;
  IF @MovementType='Inbound' SET @Create=1;
  EXEC dbo.SP_Inventory_Lock @P,@W,@Create,@I OUTPUT;
  SET @Old=(SELECT OnHandQuantity,ReservedQuantity,AvailableQuantity FROM dbo.Inventory WHERE InventoryID=@I FOR JSON PATH,WITHOUT_ARRAY_WRAPPER);
  IF @MovementType='Outbound'
  BEGIN
   UPDATE dbo.Inventory SET OnHandQuantity=OnHandQuantity-@Quantity WHERE InventoryID=@I AND AvailableQuantity>=@Quantity;
   IF @@ROWCOUNT=0 THROW 50007,'Insufficient available stock.',1;
  END
  ELSE UPDATE dbo.Inventory SET OnHandQuantity=OnHandQuantity+@Quantity WHERE InventoryID=@I;
  INSERT dbo.InventoryMovements(InventoryID,MovementType,Quantity,ActorID,OperationReference,Reason) VALUES(@I,@MovementType,@Quantity,@ActorID,@OperationReference,@Reason);
  SET @M=CONVERT(bigint,SCOPE_IDENTITY()); SELECT @Result=PublicID FROM dbo.InventoryMovements WHERE MovementID=@M;
  SET @New=JSON_MODIFY(@Payload,'$.Balance',JSON_QUERY((SELECT OnHandQuantity,ReservedQuantity,AvailableQuantity FROM dbo.Inventory WHERE InventoryID=@I FOR JSON PATH,WITHOUT_ARRAY_WRAPPER)));
  EXEC dbo.SP_Operation_End @ActorID,'InventoryMovement',@M,'MoveStock',@OperationReference,@Hash,@Result,@New,@Old;
  COMMIT;
  SELECT @Result AS PublicID,CAST(0 AS bit) AS Replayed;
 END TRY
 BEGIN CATCH
  IF XACT_STATE()<>0 ROLLBACK; THROW;
 END CATCH;
END;
GO
CREATE PROCEDURE api.SP_Reservations_Create @ActorPublicID varchar(32), @OperationReference varchar(64), @InventoryPublicID varchar(32), @OrderReference varchar(64), @Quantity int, @RequestingWarehousePublicID varchar(32)=NULL
AS
BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 IF @@TRANCOUNT<>0 THROW 50009,'Call without an ambient transaction.',1;
 BEGIN TRY
  BEGIN TRAN;
  DECLARE @ActorID int;
  EXEC dbo.SP_Actor_Resolve @ActorPublicID,1,0,@ActorID OUTPUT;
  DECLARE @Payload nvarchar(max)=(SELECT @InventoryPublicID AS Inventory,@OrderReference AS OrderReference,@Quantity AS Quantity,@RequestingWarehousePublicID AS RequestingWarehouse FOR JSON PATH,WITHOUT_ARRAY_WRAPPER,INCLUDE_NULL_VALUES),@Hash binary(32),@Replay bit,@Result varchar(32);
  SET @Hash=HASHBYTES('SHA2_256',@Payload);
  EXEC dbo.SP_Operation_Begin @ActorID,'Reserve',@OperationReference,@Hash,@Replay OUTPUT,@Result OUTPUT;
  IF @Replay=1 BEGIN COMMIT; SELECT @Result AS PublicID,CAST(1 AS bit) AS Replayed; RETURN; END;
  IF @Quantity IS NULL OR @Quantity<=0 OR NULLIF(LTRIM(RTRIM(@OrderReference)),'') IS NULL THROW 50002,'Invalid reservation.',1;
  DECLARE @I int,@P int,@W int,@Locked int,@R int,@Requester int,@Old nvarchar(max),@New nvarchar(max);
  SELECT @I=InventoryID,@P=ProductID,@W=WarehouseID FROM dbo.Inventory WHERE PublicID=@InventoryPublicID AND IsDeleted=0;
  IF @I IS NULL THROW 50006,'Inventory not found.',1;
  EXEC dbo.SP_Warehouse_Authorize @ActorID,@W;
  IF @RequestingWarehousePublicID IS NOT NULL
  BEGIN
   SELECT @Requester=WarehouseID FROM dbo.Warehouses WITH(HOLDLOCK) WHERE PublicID=@RequestingWarehousePublicID AND IsActive=1;
   IF @Requester IS NULL THROW 50006,'Requesting warehouse not found.',1;
   EXEC dbo.SP_Warehouse_Authorize @ActorID,@Requester;
  END;
  EXEC dbo.SP_Inventory_Lock @P,@W,0,@Locked OUTPUT;
  IF @Locked<>@I THROW 50006,'Inventory no longer active.',1;
  SET @Old=(SELECT OnHandQuantity,ReservedQuantity,AvailableQuantity FROM dbo.Inventory WHERE InventoryID=@I FOR JSON PATH,WITHOUT_ARRAY_WRAPPER);
  UPDATE dbo.Inventory SET ReservedQuantity=ReservedQuantity+@Quantity WHERE InventoryID=@I AND AvailableQuantity>=@Quantity;
  IF @@ROWCOUNT=0 THROW 50007,'Insufficient available stock.',1;
  INSERT dbo.Reservations(InventoryID,RequestingWarehouseID,OrderReference,RequestReference,Quantity,ReservedBy) VALUES(@I,@Requester,@OrderReference,@OperationReference,@Quantity,@ActorID);
  SET @R=CONVERT(int,SCOPE_IDENTITY()); SELECT @Result=PublicID FROM dbo.Reservations WHERE ReservationID=@R;
  SET @New=JSON_MODIFY(@Payload,'$.Balance',JSON_QUERY((SELECT OnHandQuantity,ReservedQuantity,AvailableQuantity FROM dbo.Inventory WHERE InventoryID=@I FOR JSON PATH,WITHOUT_ARRAY_WRAPPER)));
  EXEC dbo.SP_Operation_End @ActorID,'Reservation',@R,'Reserve',@OperationReference,@Hash,@Result,@New,@Old;
  COMMIT;
  SELECT @Result AS PublicID,CAST(0 AS bit) AS Replayed;
 END TRY
 BEGIN CATCH
  IF XACT_STATE()<>0 ROLLBACK; THROW;
 END CATCH;
END;
GO
CREATE PROCEDURE api.SP_Reservations_Resolve @ActorPublicID varchar(32), @OperationReference varchar(64), @ReservationPublicID varchar(32), @Resolution varchar(12)
AS
BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 IF @@TRANCOUNT<>0 THROW 50009,'Call without an ambient transaction.',1;
 BEGIN TRY
  BEGIN TRAN;
  DECLARE @ActorID int;
  EXEC dbo.SP_Actor_Resolve @ActorPublicID,1,0,@ActorID OUTPUT;
  DECLARE @Payload nvarchar(max)=(SELECT @ReservationPublicID AS Reservation,@Resolution AS Resolution FOR JSON PATH,WITHOUT_ARRAY_WRAPPER,INCLUDE_NULL_VALUES),@Hash binary(32),@Replay bit,@Result varchar(32);
  SET @Hash=HASHBYTES('SHA2_256',@Payload);
  EXEC dbo.SP_Operation_Begin @ActorID,'ResolveReservation',@OperationReference,@Hash,@Replay OUTPUT,@Result OUTPUT;
  IF @Replay=1 BEGIN COMMIT; SELECT @Result AS PublicID,CAST(1 AS bit) AS Replayed; RETURN; END;
  IF @Resolution IS NULL OR @Resolution NOT IN ('Fulfilled','Cancelled') THROW 50002,'Invalid resolution.',1;
  DECLARE @R int,@I int,@P int,@W int,@Locked int,@Q int,@Status varchar(12),@Old nvarchar(max),@New nvarchar(max);
  SELECT @R=r.ReservationID,@I=r.InventoryID,@Q=r.Quantity,@Status=r.Status,@P=i.ProductID,@W=i.WarehouseID FROM dbo.Reservations r WITH(UPDLOCK) JOIN dbo.Inventory i ON i.InventoryID=r.InventoryID WHERE r.PublicID=@ReservationPublicID;
  IF @R IS NULL THROW 50006,'Reservation not found.',1;
  EXEC dbo.SP_Warehouse_Authorize @ActorID,@W;
  IF @Status<>'Reserved' THROW 50008,'Reservation already resolved.',1;
  EXEC dbo.SP_Inventory_Lock @P,@W,0,@Locked OUTPUT;
  IF @Locked<>@I THROW 50006,'Inventory no longer active.',1;
  UPDATE dbo.Inventory SET ReservedQuantity=ReservedQuantity-@Q,OnHandQuantity=OnHandQuantity-CASE WHEN @Resolution='Fulfilled' THEN @Q ELSE 0 END WHERE InventoryID=@I AND ReservedQuantity>=@Q;
  IF @@ROWCOUNT=0 THROW 50007,'Reserved balance inconsistent.',1;
  UPDATE dbo.Reservations SET Status=@Resolution,ResolvedAt=SYSUTCDATETIME(),ResolvedBy=@ActorID WHERE ReservationID=@R;
  IF @Resolution='Fulfilled' INSERT dbo.InventoryMovements(InventoryID,MovementType,Quantity,ActorID,ReservationID,OperationReference,Reason) VALUES(@I,'Outbound',@Q,@ActorID,@R,@OperationReference,N'Reservation fulfilled');
  SET @Result=@ReservationPublicID;
  SET @Old=(SELECT @Status AS Status FOR JSON PATH,WITHOUT_ARRAY_WRAPPER); SET @New=(SELECT @Resolution AS Status FOR JSON PATH,WITHOUT_ARRAY_WRAPPER);
  EXEC dbo.SP_Operation_End @ActorID,'Reservation',@R,'ResolveReservation',@OperationReference,@Hash,@Result,@New,@Old;
  COMMIT;
  SELECT @Result AS PublicID,CAST(0 AS bit) AS Replayed;
 END TRY
 BEGIN CATCH
  IF XACT_STATE()<>0 ROLLBACK; THROW;
 END CATCH;
END;
GO
CREATE PROCEDURE api.SP_Inventory_SoftDelete @ActorPublicID varchar(32), @OperationReference varchar(64), @InventoryPublicID varchar(32)
AS
BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 IF @@TRANCOUNT<>0 THROW 50009,'Call without an ambient transaction.',1;
 BEGIN TRY
  BEGIN TRAN;
  DECLARE @ActorID int;
  EXEC dbo.SP_Actor_Resolve @ActorPublicID,1,1,@ActorID OUTPUT;
  DECLARE @Payload nvarchar(max)=(SELECT @InventoryPublicID AS Inventory FOR JSON PATH,WITHOUT_ARRAY_WRAPPER,INCLUDE_NULL_VALUES),@Hash binary(32),@Replay bit,@Result varchar(32);
  SET @Hash=HASHBYTES('SHA2_256',@Payload);
  EXEC dbo.SP_Operation_Begin @ActorID,'DeleteInventory',@OperationReference,@Hash,@Replay OUTPUT,@Result OUTPUT;
  IF @Replay=1 BEGIN COMMIT; SELECT @Result AS PublicID,CAST(1 AS bit) AS Replayed; RETURN; END;
  DECLARE @I int,@P int,@W int,@Locked int;
  SELECT @I=InventoryID,@P=ProductID,@W=WarehouseID FROM dbo.Inventory WHERE PublicID=@InventoryPublicID AND IsDeleted=0;
  IF @I IS NULL THROW 50006,'Inventory not found.',1;
  EXEC dbo.SP_Inventory_Lock @P,@W,0,@Locked OUTPUT;
  IF @Locked<>@I THROW 50006,'Inventory no longer active.',1;
  UPDATE dbo.Inventory SET IsDeleted=1 WHERE InventoryID=@I AND OnHandQuantity=0 AND ReservedQuantity=0;
  IF @@ROWCOUNT=0 THROW 50008,'Inventory must be empty.',1;
  SET @Result=@InventoryPublicID;
  EXEC dbo.SP_Operation_End @ActorID,'Inventory',@I,'DeleteInventory',@OperationReference,@Hash,@Result,N'{"IsDeleted":true}',N'{"IsDeleted":false}';
  COMMIT;
  SELECT @Result AS PublicID,CAST(0 AS bit) AS Replayed;
 END TRY
 BEGIN CATCH
  IF XACT_STATE()<>0 ROLLBACK; THROW;
 END CATCH;
END;
GO
CREATE PROCEDURE api.SP_Transfers_Create @ActorPublicID varchar(32), @OperationReference varchar(64), @SourceWarehousePublicID varchar(32), @DestinationWarehousePublicID varchar(32), @ItemsJson nvarchar(max)
AS
BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 IF @@TRANCOUNT<>0 THROW 50009,'Call without an ambient transaction.',1;
 BEGIN TRY
  BEGIN TRAN;
  DECLARE @ActorID int;
  EXEC dbo.SP_Actor_Resolve @ActorPublicID,1,0,@ActorID OUTPUT;
  DECLARE @Payload nvarchar(max)=(SELECT @SourceWarehousePublicID AS Source,@DestinationWarehousePublicID AS Destination,@ItemsJson AS Items FOR JSON PATH,WITHOUT_ARRAY_WRAPPER,INCLUDE_NULL_VALUES),@Hash binary(32),@Replay bit,@Result varchar(32);
  SET @Hash=HASHBYTES('SHA2_256',@Payload);
  EXEC dbo.SP_Operation_Begin @ActorID,'CreateTransfer',@OperationReference,@Hash,@Replay OUTPUT,@Result OUTPUT;
  IF @Replay=1 BEGIN COMMIT; SELECT @Result AS PublicID,CAST(1 AS bit) AS Replayed; RETURN; END;
  DECLARE @S int,@D int,@T int;
  SELECT @S=WarehouseID FROM dbo.Warehouses WITH(HOLDLOCK) WHERE PublicID=@SourceWarehousePublicID AND IsActive=1;
  SELECT @D=WarehouseID FROM dbo.Warehouses WITH(HOLDLOCK) WHERE PublicID=@DestinationWarehousePublicID AND IsActive=1;
  IF @S IS NULL OR @D IS NULL OR @S=@D THROW 50002,'Invalid warehouses.',1;
  EXEC dbo.SP_Warehouse_Authorize @ActorID,@S;
  IF @ItemsJson IS NULL OR ISJSON(@ItemsJson,ARRAY)<>1 THROW 50002,'Items must be a JSON array.',1;
  DECLARE @Items table(ProductID int NULL,Quantity int NULL);
  INSERT @Items SELECT p.ProductID,TRY_CONVERT(int,j.Quantity) FROM OPENJSON(@ItemsJson) WITH(ProductPublicID varchar(32) '$.productPublicId',Quantity nvarchar(100) '$.quantity') j LEFT JOIN dbo.Products p WITH(HOLDLOCK) ON p.PublicID=j.ProductPublicID AND p.IsActive=1;
  IF NOT EXISTS(SELECT 1 FROM @Items) OR EXISTS(SELECT 1 FROM @Items WHERE ProductID IS NULL OR Quantity IS NULL OR Quantity<=0) OR EXISTS(SELECT ProductID FROM @Items GROUP BY ProductID HAVING COUNT(*)>1) THROW 50002,'Invalid or duplicate transfer items.',1;
  INSERT dbo.Transfers(SourceWarehouseID,DestinationWarehouseID,CreatedBy) VALUES(@S,@D,@ActorID); SET @T=CONVERT(int,SCOPE_IDENTITY());
  INSERT dbo.TransferItems(TransferID,ProductID,SentQuantity) SELECT @T,ProductID,Quantity FROM @Items;
  SELECT @Result=PublicID FROM dbo.Transfers WHERE TransferID=@T;
  EXEC dbo.SP_Operation_End @ActorID,'Transfer',@T,'CreateTransfer',@OperationReference,@Hash,@Result,@Payload;
  COMMIT;
  SELECT @Result AS PublicID,CAST(0 AS bit) AS Replayed;
 END TRY
 BEGIN CATCH
  IF XACT_STATE()<>0 ROLLBACK; THROW;
 END CATCH;
END;
GO
CREATE PROCEDURE api.SP_Transfers_Send @ActorPublicID varchar(32), @OperationReference varchar(64), @TransferPublicID varchar(32)
AS
BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 IF @@TRANCOUNT<>0 THROW 50009,'Call without an ambient transaction.',1;
 BEGIN TRY
  BEGIN TRAN;
  DECLARE @ActorID int;
  EXEC dbo.SP_Actor_Resolve @ActorPublicID,1,0,@ActorID OUTPUT;
  DECLARE @Payload nvarchar(max)=(SELECT @TransferPublicID AS Transfer FOR JSON PATH,WITHOUT_ARRAY_WRAPPER,INCLUDE_NULL_VALUES),@Hash binary(32),@Replay bit,@Result varchar(32);
  SET @Hash=HASHBYTES('SHA2_256',@Payload);
  EXEC dbo.SP_Operation_Begin @ActorID,'SendTransfer',@OperationReference,@Hash,@Replay OUTPUT,@Result OUTPUT;
  IF @Replay=1 BEGIN COMMIT; SELECT @Result AS PublicID,CAST(1 AS bit) AS Replayed; RETURN; END;
  DECLARE @T int,@S int,@D int,@Status varchar(20),@P int,@Q int,@Line int,@I int,@LastP int=0;
  SELECT @T=TransferID,@S=SourceWarehouseID,@D=DestinationWarehouseID,@Status=Status FROM dbo.Transfers WITH(UPDLOCK) WHERE PublicID=@TransferPublicID;
  IF @T IS NULL THROW 50006,'Transfer not found.',1;
  EXEC dbo.SP_Warehouse_Authorize @ActorID,@S;
  IF @Status<>'Draft' THROW 50008,'Only draft transfers may be sent.',1;
  IF NOT EXISTS(SELECT 1 FROM dbo.Warehouses WITH(HOLDLOCK) WHERE WarehouseID=@D AND IsActive=1) THROW 50005,'Destination is inactive.',1;
  IF NOT EXISTS(SELECT 1 FROM dbo.TransferItems WHERE TransferID=@T) THROW 50002,'Empty transfer.',1;
  -- Acquire product balance locks in a consistent order; entire dispatch rolls back on any line failure.
  WHILE 1=1
  BEGIN
   SET @P=NULL;
   SELECT TOP(1) @P=ProductID,@Q=SentQuantity,@Line=TransferItemID FROM dbo.TransferItems WHERE TransferID=@T AND ProductID>@LastP ORDER BY ProductID;
   IF @P IS NULL BREAK;
   EXEC dbo.SP_Inventory_Lock @P,@S,0,@I OUTPUT;
   UPDATE dbo.Inventory SET OnHandQuantity=OnHandQuantity-@Q WHERE InventoryID=@I AND AvailableQuantity>=@Q;
   IF @@ROWCOUNT=0 THROW 50007,'Insufficient stock for transfer.',1;
   INSERT dbo.InventoryMovements(InventoryID,MovementType,Quantity,ActorID,TransferItemID,OperationReference,Reason) VALUES(@I,'Outbound',@Q,@ActorID,@Line,@OperationReference,N'Transfer dispatched');
   SET @LastP=@P;
  END;
  UPDATE dbo.Transfers SET Status='InTransit',SentBy=@ActorID,SentAt=SYSUTCDATETIME() WHERE TransferID=@T;
  SET @Result=@TransferPublicID;
  EXEC dbo.SP_Operation_End @ActorID,'Transfer',@T,'SendTransfer',@OperationReference,@Hash,@Result,N'{"Status":"InTransit"}',N'{"Status":"Draft"}';
  COMMIT;
  SELECT @Result AS PublicID,CAST(0 AS bit) AS Replayed;
 END TRY
 BEGIN CATCH
  IF XACT_STATE()<>0 ROLLBACK; THROW;
 END CATCH;
END;
GO
CREATE PROCEDURE api.SP_Transfers_Receive @ActorPublicID varchar(32), @OperationReference varchar(64), @TransferPublicID varchar(32), @ProductPublicID varchar(32), @Quantity int
AS
BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 IF @@TRANCOUNT<>0 THROW 50009,'Call without an ambient transaction.',1;
 BEGIN TRY
  BEGIN TRAN;
  DECLARE @ActorID int;
  EXEC dbo.SP_Actor_Resolve @ActorPublicID,1,0,@ActorID OUTPUT;
  DECLARE @Payload nvarchar(max)=(SELECT @TransferPublicID AS Transfer,@ProductPublicID AS Product,@Quantity AS Quantity FOR JSON PATH,WITHOUT_ARRAY_WRAPPER,INCLUDE_NULL_VALUES),@Hash binary(32),@Replay bit,@Result varchar(32);
  SET @Hash=HASHBYTES('SHA2_256',@Payload);
  EXEC dbo.SP_Operation_Begin @ActorID,'ReceiveTransfer',@OperationReference,@Hash,@Replay OUTPUT,@Result OUTPUT;
  IF @Replay=1 BEGIN COMMIT; SELECT @Result AS PublicID,CAST(1 AS bit) AS Replayed; RETURN; END;
  IF @Quantity IS NULL OR @Quantity<=0 THROW 50002,'Invalid quantity.',1;
  DECLARE @T int,@D int,@Status varchar(20),@P int,@I int,@Line int,@NewStatus varchar(20),@New nvarchar(max),@Old nvarchar(max),@OldReceived int,@NewReceived int;
  SELECT @T=TransferID,@D=DestinationWarehouseID,@Status=Status FROM dbo.Transfers WITH(UPDLOCK) WHERE PublicID=@TransferPublicID;
  IF @T IS NULL THROW 50006,'Transfer not found.',1;
  EXEC dbo.SP_Warehouse_Authorize @ActorID,@D;
  IF @Status NOT IN ('InTransit','PartiallyReceived') THROW 50008,'Transfer is not receivable.',1;
  SELECT @P=ProductID FROM dbo.Products WHERE PublicID=@ProductPublicID;
  SELECT @Line=TransferItemID,@OldReceived=ReceivedQuantity FROM dbo.TransferItems WHERE TransferID=@T AND ProductID=@P;
  IF @Line IS NULL THROW 50006,'Transfer item not found.',1;
  UPDATE dbo.TransferItems SET ReceivedQuantity=ReceivedQuantity+@Quantity WHERE TransferItemID=@Line AND SentQuantity-ReceivedQuantity>=@Quantity;
  IF @@ROWCOUNT=0 THROW 50007,'Receipt exceeds remaining quantity.',1;
  EXEC dbo.SP_Inventory_Lock @P,@D,1,@I OUTPUT;
  UPDATE dbo.Inventory SET OnHandQuantity=OnHandQuantity+@Quantity WHERE InventoryID=@I;
  INSERT dbo.InventoryMovements(InventoryID,MovementType,Quantity,ActorID,TransferItemID,OperationReference,Reason) VALUES(@I,'Inbound',@Quantity,@ActorID,@Line,@OperationReference,N'Transfer receipt');
  IF EXISTS(SELECT 1 FROM dbo.TransferItems WHERE TransferID=@T AND ReceivedQuantity<SentQuantity)
  BEGIN SET @NewStatus='PartiallyReceived'; UPDATE dbo.Transfers SET Status=@NewStatus WHERE TransferID=@T; END
  ELSE BEGIN SET @NewStatus='Received'; UPDATE dbo.Transfers SET Status=@NewStatus,ReceivedBy=@ActorID,ReceivedAt=SYSUTCDATETIME() WHERE TransferID=@T; END;
  SET @Result=@TransferPublicID;
  SET @NewReceived=@OldReceived+@Quantity;
  SET @Old=(SELECT @Status AS Status,@ProductPublicID AS Product,@OldReceived AS ReceivedQuantity FOR JSON PATH,WITHOUT_ARRAY_WRAPPER);
  SET @New=(SELECT @NewStatus AS Status,@ProductPublicID AS Product,@Quantity AS Quantity,@NewReceived AS ReceivedQuantity FOR JSON PATH,WITHOUT_ARRAY_WRAPPER);
  EXEC dbo.SP_Operation_End @ActorID,'Transfer',@T,'ReceiveTransfer',@OperationReference,@Hash,@Result,@New,@Old;
  COMMIT;
  SELECT @Result AS PublicID,CAST(0 AS bit) AS Replayed;
 END TRY
 BEGIN CATCH
  IF XACT_STATE()<>0 ROLLBACK; THROW;
 END CATCH;
END;
GO
CREATE PROCEDURE api.SP_Transfers_Cancel @ActorPublicID varchar(32), @OperationReference varchar(64), @TransferPublicID varchar(32)
AS
BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 IF @@TRANCOUNT<>0 THROW 50009,'Call without an ambient transaction.',1;
 BEGIN TRY
  BEGIN TRAN;
  DECLARE @ActorID int;
  EXEC dbo.SP_Actor_Resolve @ActorPublicID,1,0,@ActorID OUTPUT;
  DECLARE @Payload nvarchar(max)=(SELECT @TransferPublicID AS Transfer FOR JSON PATH,WITHOUT_ARRAY_WRAPPER,INCLUDE_NULL_VALUES),@Hash binary(32),@Replay bit,@Result varchar(32);
  SET @Hash=HASHBYTES('SHA2_256',@Payload);
  EXEC dbo.SP_Operation_Begin @ActorID,'CancelTransfer',@OperationReference,@Hash,@Replay OUTPUT,@Result OUTPUT;
  IF @Replay=1 BEGIN COMMIT; SELECT @Result AS PublicID,CAST(1 AS bit) AS Replayed; RETURN; END;
  DECLARE @T int,@S int,@Status varchar(20);
  SELECT @T=TransferID,@S=SourceWarehouseID,@Status=Status FROM dbo.Transfers WITH(UPDLOCK) WHERE PublicID=@TransferPublicID;
  IF @T IS NULL THROW 50006,'Transfer not found.',1;
  EXEC dbo.SP_Warehouse_Authorize @ActorID,@S;
  IF @Status<>'Draft' THROW 50008,'Only draft transfers may be cancelled.',1;
  UPDATE dbo.Transfers SET Status='Cancelled' WHERE TransferID=@T;
  SET @Result=@TransferPublicID;
  EXEC dbo.SP_Operation_End @ActorID,'Transfer',@T,'CancelTransfer',@OperationReference,@Hash,@Result,N'{"Status":"Cancelled"}',N'{"Status":"Draft"}';
  COMMIT;
  SELECT @Result AS PublicID,CAST(0 AS bit) AS Replayed;
 END TRY
 BEGIN CATCH
  IF XACT_STATE()<>0 ROLLBACK; THROW;
 END CATCH;
END;
GO
CREATE PROCEDURE api.SP_Cities_Save @ActorPublicID varchar(32), @OperationReference varchar(64), @Code varchar(12), @Name nvarchar(150)
AS
BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 IF @@TRANCOUNT<>0 THROW 50009,'Call without an ambient transaction.',1;
 BEGIN TRY
  BEGIN TRAN;
  DECLARE @ActorID int;
  EXEC dbo.SP_Actor_Resolve @ActorPublicID,1,1,@ActorID OUTPUT;
  DECLARE @Payload nvarchar(max)=(SELECT @Code AS Code,@Name AS Name FOR JSON PATH,WITHOUT_ARRAY_WRAPPER,INCLUDE_NULL_VALUES),@Hash binary(32),@Replay bit,@Result varchar(32);
  SET @Hash=HASHBYTES('SHA2_256',@Payload);
  EXEC dbo.SP_Operation_Begin @ActorID,'SaveCity',@OperationReference,@Hash,@Replay OUTPUT,@Result OUTPUT;
  IF @Replay=1 BEGIN COMMIT; SELECT @Result AS PublicID,CAST(1 AS bit) AS Replayed; RETURN; END;
  IF NULLIF(LTRIM(RTRIM(@Code)),'') IS NULL OR NULLIF(LTRIM(RTRIM(@Name)),'') IS NULL THROW 50002,'Invalid city.',1;
  DECLARE @ID int,@Old nvarchar(max);
  SELECT @ID=CityID FROM dbo.Cities WITH(UPDLOCK,HOLDLOCK) WHERE Code=@Code;
  IF @ID IS NOT NULL SET @Old=(SELECT Name FROM dbo.Cities WHERE CityID=@ID FOR JSON PATH,WITHOUT_ARRAY_WRAPPER);
  IF @ID IS NULL BEGIN INSERT dbo.Cities(Code,Name) VALUES(@Code,@Name); SET @ID=CONVERT(int,SCOPE_IDENTITY()); END
  ELSE UPDATE dbo.Cities SET Name=@Name WHERE CityID=@ID;
  SET @Result=@Code;
  EXEC dbo.SP_Operation_End @ActorID,'City',@ID,'SaveCity',@OperationReference,@Hash,@Result,@Payload,@Old;
  COMMIT;
  SELECT @Result AS PublicID,CAST(0 AS bit) AS Replayed;
 END TRY
 BEGIN CATCH
  IF XACT_STATE()<>0 ROLLBACK; THROW;
 END CATCH;
END;
GO
CREATE PROCEDURE api.SP_Products_Save @ActorPublicID varchar(32), @OperationReference varchar(64), @SKU varchar(50), @Name nvarchar(150), @Description nvarchar(500)=NULL, @ProductPublicID varchar(32)=NULL
AS
BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 IF @@TRANCOUNT<>0 THROW 50009,'Call without an ambient transaction.',1;
 BEGIN TRY
  BEGIN TRAN;
  DECLARE @ActorID int;
  EXEC dbo.SP_Actor_Resolve @ActorPublicID,1,1,@ActorID OUTPUT;
  DECLARE @Payload nvarchar(max)=(SELECT @SKU AS SKU,@Name AS Name,@Description AS Description,@ProductPublicID AS Product FOR JSON PATH,WITHOUT_ARRAY_WRAPPER,INCLUDE_NULL_VALUES),@Hash binary(32),@Replay bit,@Result varchar(32);
  SET @Hash=HASHBYTES('SHA2_256',@Payload);
  EXEC dbo.SP_Operation_Begin @ActorID,'SaveProduct',@OperationReference,@Hash,@Replay OUTPUT,@Result OUTPUT;
  IF @Replay=1 BEGIN COMMIT; SELECT @Result AS PublicID,CAST(1 AS bit) AS Replayed; RETURN; END;
  IF NULLIF(LTRIM(RTRIM(@SKU)),'') IS NULL OR NULLIF(LTRIM(RTRIM(@Name)),'') IS NULL THROW 50002,'Invalid product.',1;
  DECLARE @ID int,@Old nvarchar(max);
  IF @ProductPublicID IS NULL BEGIN INSERT dbo.Products(SKU,Name,Description) VALUES(@SKU,@Name,@Description); SET @ID=CONVERT(int,SCOPE_IDENTITY()); END
  ELSE BEGIN
   SELECT @ID=ProductID FROM dbo.Products WITH(UPDLOCK) WHERE PublicID=@ProductPublicID;
   IF @ID IS NULL THROW 50006,'Product not found.',1;
   SET @Old=(SELECT SKU,Name,Description FROM dbo.Products WHERE ProductID=@ID FOR JSON PATH,WITHOUT_ARRAY_WRAPPER,INCLUDE_NULL_VALUES);
   UPDATE dbo.Products SET SKU=@SKU,Name=@Name,Description=@Description WHERE ProductID=@ID;
  END;
  SELECT @Result=PublicID FROM dbo.Products WHERE ProductID=@ID;
  EXEC dbo.SP_Operation_End @ActorID,'Product',@ID,'SaveProduct',@OperationReference,@Hash,@Result,@Payload,@Old;
  COMMIT;
  SELECT @Result AS PublicID,CAST(0 AS bit) AS Replayed;
 END TRY
 BEGIN CATCH
  IF XACT_STATE()<>0 ROLLBACK; THROW;
 END CATCH;
END;
GO
CREATE PROCEDURE api.SP_Warehouses_Save @ActorPublicID varchar(32), @OperationReference varchar(64), @Code varchar(30), @Name nvarchar(150), @CityCode varchar(12), @Address nvarchar(500), @CapacityM2 decimal(12,2)=NULL,@WarehousePublicID varchar(32)=NULL
AS
BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 IF @@TRANCOUNT<>0 THROW 50009,'Call without an ambient transaction.',1;
 BEGIN TRY
  BEGIN TRAN;
  DECLARE @ActorID int;
  EXEC dbo.SP_Actor_Resolve @ActorPublicID,1,1,@ActorID OUTPUT;
  DECLARE @Payload nvarchar(max)=(SELECT @Code AS Code,@Name AS Name,@CityCode AS CityCode,@Address AS Address,@CapacityM2 AS CapacityM2,@WarehousePublicID AS Warehouse FOR JSON PATH,WITHOUT_ARRAY_WRAPPER,INCLUDE_NULL_VALUES),@Hash binary(32),@Replay bit,@Result varchar(32);
  SET @Hash=HASHBYTES('SHA2_256',@Payload);
  EXEC dbo.SP_Operation_Begin @ActorID,'SaveWarehouse',@OperationReference,@Hash,@Replay OUTPUT,@Result OUTPUT;
  IF @Replay=1 BEGIN COMMIT; SELECT @Result AS PublicID,CAST(1 AS bit) AS Replayed; RETURN; END;
  IF NULLIF(LTRIM(RTRIM(@Code)),'') IS NULL OR NULLIF(LTRIM(RTRIM(@Name)),'') IS NULL OR NULLIF(LTRIM(RTRIM(@Address)),'') IS NULL OR (@CapacityM2 IS NOT NULL AND @CapacityM2<=0) THROW 50002,'Invalid warehouse.',1;
  DECLARE @C int=(SELECT CityID FROM dbo.Cities WHERE Code=@CityCode),@ID int,@Old nvarchar(max);
  IF @C IS NULL THROW 50006,'City not found.',1;
  IF @WarehousePublicID IS NULL BEGIN INSERT dbo.Warehouses(Code,Name,CityID,Address,CapacityM2) VALUES(@Code,@Name,@C,@Address,@CapacityM2); SET @ID=CONVERT(int,SCOPE_IDENTITY()); END
  ELSE BEGIN
   SELECT @ID=WarehouseID FROM dbo.Warehouses WITH(UPDLOCK) WHERE PublicID=@WarehousePublicID;
   IF @ID IS NULL THROW 50006,'Warehouse not found.',1;
   SET @Old=(SELECT w.Code,w.Name,c.Code CityCode,w.Address,w.CapacityM2 FROM dbo.Warehouses w JOIN dbo.Cities c ON c.CityID=w.CityID WHERE w.WarehouseID=@ID FOR JSON PATH,WITHOUT_ARRAY_WRAPPER,INCLUDE_NULL_VALUES);
   UPDATE dbo.Warehouses SET Code=@Code,Name=@Name,CityID=@C,Address=@Address,CapacityM2=@CapacityM2 WHERE WarehouseID=@ID;
  END;
  SELECT @Result=PublicID FROM dbo.Warehouses WHERE WarehouseID=@ID;
  EXEC dbo.SP_Operation_End @ActorID,'Warehouse',@ID,'SaveWarehouse',@OperationReference,@Hash,@Result,@Payload,@Old;
  COMMIT;
  SELECT @Result AS PublicID,CAST(0 AS bit) AS Replayed;
 END TRY
 BEGIN CATCH
  IF XACT_STATE()<>0 ROLLBACK; THROW;
 END CATCH;
END;
GO
CREATE PROCEDURE api.SP_Products_SetActive @ActorPublicID varchar(32), @OperationReference varchar(64), @ProductPublicID varchar(32), @IsActive bit
AS
BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 IF @@TRANCOUNT<>0 THROW 50009,'Call without an ambient transaction.',1;
 BEGIN TRY
  BEGIN TRAN;
  DECLARE @ActorID int;
  EXEC dbo.SP_Actor_Resolve @ActorPublicID,1,1,@ActorID OUTPUT;
  DECLARE @Payload nvarchar(max)=(SELECT @ProductPublicID AS Product,@IsActive AS IsActive FOR JSON PATH,WITHOUT_ARRAY_WRAPPER,INCLUDE_NULL_VALUES),@Hash binary(32),@Replay bit,@Result varchar(32);
  SET @Hash=HASHBYTES('SHA2_256',@Payload);
  EXEC dbo.SP_Operation_Begin @ActorID,'SetProductActive',@OperationReference,@Hash,@Replay OUTPUT,@Result OUTPUT;
  IF @Replay=1 BEGIN COMMIT; SELECT @Result AS PublicID,CAST(1 AS bit) AS Replayed; RETURN; END;
  DECLARE @ID int,@Was bit,@Old nvarchar(max),@New nvarchar(max);
  IF @IsActive IS NULL THROW 50002,'Status required.',1;
  SELECT @ID=ProductID,@Was=IsActive FROM dbo.Products WITH(XLOCK,HOLDLOCK) WHERE PublicID=@ProductPublicID;
  IF @ID IS NULL THROW 50006,'Product not found.',1;
  IF @IsActive=0 AND (EXISTS(SELECT 1 FROM dbo.Inventory WHERE ProductID=@ID AND IsDeleted=0 AND OnHandQuantity>0) OR EXISTS(SELECT 1 FROM dbo.TransferItems ti JOIN dbo.Transfers t ON t.TransferID=ti.TransferID WHERE ti.ProductID=@ID AND t.Status IN ('Draft','InTransit','PartiallyReceived'))) THROW 50008,'Product has stock or open transfers.',1;
  UPDATE dbo.Products SET IsActive=@IsActive WHERE ProductID=@ID;
  SET @Result=@ProductPublicID; SET @Old=(SELECT @Was AS IsActive FOR JSON PATH,WITHOUT_ARRAY_WRAPPER); SET @New=(SELECT @IsActive AS IsActive FOR JSON PATH,WITHOUT_ARRAY_WRAPPER);
  EXEC dbo.SP_Operation_End @ActorID,'Product',@ID,'SetProductActive',@OperationReference,@Hash,@Result,@New,@Old;
  COMMIT;
  SELECT @Result AS PublicID,CAST(0 AS bit) AS Replayed;
 END TRY
 BEGIN CATCH
  IF XACT_STATE()<>0 ROLLBACK; THROW;
 END CATCH;
END;
GO
CREATE PROCEDURE api.SP_Warehouses_SetActive @ActorPublicID varchar(32), @OperationReference varchar(64), @WarehousePublicID varchar(32), @IsActive bit
AS
BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 IF @@TRANCOUNT<>0 THROW 50009,'Call without an ambient transaction.',1;
 BEGIN TRY
  BEGIN TRAN;
  DECLARE @ActorID int;
  EXEC dbo.SP_Actor_Resolve @ActorPublicID,1,1,@ActorID OUTPUT;
  DECLARE @Payload nvarchar(max)=(SELECT @WarehousePublicID AS Warehouse,@IsActive AS IsActive FOR JSON PATH,WITHOUT_ARRAY_WRAPPER,INCLUDE_NULL_VALUES),@Hash binary(32),@Replay bit,@Result varchar(32);
  SET @Hash=HASHBYTES('SHA2_256',@Payload);
  EXEC dbo.SP_Operation_Begin @ActorID,'SetWarehouseActive',@OperationReference,@Hash,@Replay OUTPUT,@Result OUTPUT;
  IF @Replay=1 BEGIN COMMIT; SELECT @Result AS PublicID,CAST(1 AS bit) AS Replayed; RETURN; END;
  DECLARE @ID int,@Was bit,@Old nvarchar(max),@New nvarchar(max);
  IF @IsActive IS NULL THROW 50002,'Status required.',1;
  SELECT @ID=WarehouseID,@Was=IsActive FROM dbo.Warehouses WITH(XLOCK,HOLDLOCK) WHERE PublicID=@WarehousePublicID;
  IF @ID IS NULL THROW 50006,'Warehouse not found.',1;
  IF @IsActive=0 AND (EXISTS(SELECT 1 FROM dbo.Inventory WHERE WarehouseID=@ID AND IsDeleted=0 AND OnHandQuantity>0) OR EXISTS(SELECT 1 FROM dbo.Reservations WHERE RequestingWarehouseID=@ID AND Status='Reserved') OR EXISTS(SELECT 1 FROM dbo.Transfers WHERE (SourceWarehouseID=@ID OR DestinationWarehouseID=@ID) AND Status IN ('Draft','InTransit','PartiallyReceived'))) THROW 50008,'Warehouse has stock or open operations.',1;
  UPDATE dbo.Warehouses SET IsActive=@IsActive WHERE WarehouseID=@ID;
  SET @Result=@WarehousePublicID; SET @Old=(SELECT @Was AS IsActive FOR JSON PATH,WITHOUT_ARRAY_WRAPPER); SET @New=(SELECT @IsActive AS IsActive FOR JSON PATH,WITHOUT_ARRAY_WRAPPER);
  EXEC dbo.SP_Operation_End @ActorID,'Warehouse',@ID,'SetWarehouseActive',@OperationReference,@Hash,@Result,@New,@Old;
  COMMIT;
  SELECT @Result AS PublicID,CAST(0 AS bit) AS Replayed;
 END TRY
 BEGIN CATCH
  IF XACT_STATE()<>0 ROLLBACK; THROW;
 END CATCH;
END;
GO
CREATE PROCEDURE api.SP_Users_Create @ActorPublicID varchar(32), @OperationReference varchar(64), @Name nvarchar(150),@Username nvarchar(100),@PasswordHash varchar(255),@RoleName varchar(30)
AS
BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 IF @@TRANCOUNT<>0 THROW 50009,'Call without an ambient transaction.',1;
 BEGIN TRY
  BEGIN TRAN;
  DECLARE @ActorID int;
  EXEC dbo.SP_Actor_Resolve @ActorPublicID,1,1,@ActorID OUTPUT;
  DECLARE @Payload nvarchar(max)=(SELECT @Name AS Name,@Username AS Username,@RoleName AS Role,@PasswordHash AS PasswordHash FOR JSON PATH,WITHOUT_ARRAY_WRAPPER,INCLUDE_NULL_VALUES),@Hash binary(32),@Replay bit,@Result varchar(32);
  SET @Hash=HASHBYTES('SHA2_256',@Payload);
  EXEC dbo.SP_Operation_Begin @ActorID,'CreateUser',@OperationReference,@Hash,@Replay OUTPUT,@Result OUTPUT;
  IF @Replay=1 BEGIN COMMIT; SELECT @Result AS PublicID,CAST(1 AS bit) AS Replayed; RETURN; END;
  DECLARE @RoleID int=(SELECT RoleID FROM dbo.Roles WHERE Name=@RoleName),@ID int,@Safe nvarchar(max);
  IF @RoleID IS NULL OR NULLIF(LTRIM(RTRIM(@Name)),'') IS NULL OR NULLIF(LTRIM(RTRIM(@Username)),'') IS NULL OR NULLIF(LTRIM(RTRIM(@PasswordHash)),'') IS NULL THROW 50002,'Invalid user.',1;
  INSERT dbo.Users(Name,Username,PasswordHash,RoleID) VALUES(@Name,@Username,@PasswordHash,@RoleID); SET @ID=CONVERT(int,SCOPE_IDENTITY());
  SELECT @Result=PublicID FROM dbo.Users WHERE UserID=@ID;
  SET @Safe=(SELECT @Name AS Name,@Username AS Username,@RoleName AS Role FOR JSON PATH,WITHOUT_ARRAY_WRAPPER);
  EXEC dbo.SP_Operation_End @ActorID,'User',@ID,'CreateUser',@OperationReference,@Hash,@Result,@Safe;
  COMMIT;
  SELECT @Result AS PublicID,CAST(0 AS bit) AS Replayed;
 END TRY
 BEGIN CATCH
  IF XACT_STATE()<>0 ROLLBACK; THROW;
 END CATCH;
END;
GO
CREATE PROCEDURE api.SP_Users_SetActive @ActorPublicID varchar(32), @OperationReference varchar(64), @UserPublicID varchar(32),@IsActive bit
AS
BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 IF @@TRANCOUNT<>0 THROW 50009,'Call without an ambient transaction.',1;
 BEGIN TRY
  BEGIN TRAN;
  DECLARE @ActorID int;
  EXEC dbo.SP_Actor_Resolve @ActorPublicID,1,1,@ActorID OUTPUT;
  DECLARE @Payload nvarchar(max)=(SELECT @UserPublicID AS UserPublicID,@IsActive AS IsActive FOR JSON PATH,WITHOUT_ARRAY_WRAPPER,INCLUDE_NULL_VALUES),@Hash binary(32),@Replay bit,@Result varchar(32);
  SET @Hash=HASHBYTES('SHA2_256',@Payload);
  EXEC dbo.SP_Operation_Begin @ActorID,'SetUserActive',@OperationReference,@Hash,@Replay OUTPUT,@Result OUTPUT;
  IF @Replay=1 BEGIN COMMIT; SELECT @Result AS PublicID,CAST(1 AS bit) AS Replayed; RETURN; END;
  DECLARE @ID int,@Was bit,@New nvarchar(max),@Old nvarchar(max);
  IF @IsActive IS NULL THROW 50002,'Status required.',1;
  SELECT @ID=UserID,@Was=IsActive FROM dbo.Users WITH(UPDLOCK) WHERE PublicID=@UserPublicID;
  IF @ID IS NULL THROW 50006,'User not found.',1;
  IF @ID=@ActorID AND @IsActive=0 THROW 50008,'Cannot deactivate own account.',1;
  UPDATE dbo.Users SET IsActive=@IsActive WHERE UserID=@ID;
  IF @IsActive=0 UPDATE dbo.RefreshTokens SET RevokedAt=SYSUTCDATETIME() WHERE UserID=@ID AND RevokedAt IS NULL;
  SET @Result=@UserPublicID; SET @Old=(SELECT @Was AS IsActive FOR JSON PATH,WITHOUT_ARRAY_WRAPPER); SET @New=(SELECT @IsActive AS IsActive FOR JSON PATH,WITHOUT_ARRAY_WRAPPER);
  EXEC dbo.SP_Operation_End @ActorID,'User',@ID,'SetUserActive',@OperationReference,@Hash,@Result,@New,@Old;
  COMMIT;
  SELECT @Result AS PublicID,CAST(0 AS bit) AS Replayed;
 END TRY
 BEGIN CATCH
  IF XACT_STATE()<>0 ROLLBACK; THROW;
 END CATCH;
END;
GO
CREATE PROCEDURE api.SP_UserWarehouses_Set @ActorPublicID varchar(32), @OperationReference varchar(64), @UserPublicID varchar(32),@WarehousePublicID varchar(32),@Assigned bit
AS
BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 IF @@TRANCOUNT<>0 THROW 50009,'Call without an ambient transaction.',1;
 BEGIN TRY
  BEGIN TRAN;
  DECLARE @ActorID int;
  EXEC dbo.SP_Actor_Resolve @ActorPublicID,1,1,@ActorID OUTPUT;
  DECLARE @Payload nvarchar(max)=(SELECT @UserPublicID AS UserPublicID,@WarehousePublicID AS Warehouse,@Assigned AS Assigned FOR JSON PATH,WITHOUT_ARRAY_WRAPPER,INCLUDE_NULL_VALUES),@Hash binary(32),@Replay bit,@Result varchar(32);
  SET @Hash=HASHBYTES('SHA2_256',@Payload);
  EXEC dbo.SP_Operation_Begin @ActorID,'SetWarehouseAssignment',@OperationReference,@Hash,@Replay OUTPUT,@Result OUTPUT;
  IF @Replay=1 BEGIN COMMIT; SELECT @Result AS PublicID,CAST(1 AS bit) AS Replayed; RETURN; END;
  DECLARE @U int=(SELECT UserID FROM dbo.Users WITH(UPDLOCK) WHERE PublicID=@UserPublicID),@W int=(SELECT WarehouseID FROM dbo.Warehouses WHERE PublicID=@WarehousePublicID);
  IF @U IS NULL OR @W IS NULL OR @Assigned IS NULL THROW 50002,'Invalid assignment.',1;
  DECLARE @WasAssigned bit=0,@Old nvarchar(max);
  IF EXISTS(SELECT 1 FROM dbo.UserWarehouses WITH(UPDLOCK,HOLDLOCK) WHERE UserID=@U AND WarehouseID=@W) SET @WasAssigned=1;
  SET @Old=(SELECT @UserPublicID AS UserPublicID,@WarehousePublicID AS Warehouse,@WasAssigned AS Assigned FOR JSON PATH,WITHOUT_ARRAY_WRAPPER);
  IF @Assigned=1 AND @WasAssigned=0 INSERT dbo.UserWarehouses VALUES(@U,@W);
  IF @Assigned=0 DELETE dbo.UserWarehouses WHERE UserID=@U AND WarehouseID=@W;
  SET @Result=@UserPublicID;
  EXEC dbo.SP_Operation_End @ActorID,'User',@U,'SetWarehouseAssignment',@OperationReference,@Hash,@Result,@Payload,@Old;
  COMMIT;
  SELECT @Result AS PublicID,CAST(0 AS bit) AS Replayed;
 END TRY
 BEGIN CATCH
  IF XACT_STATE()<>0 ROLLBACK; THROW;
 END CATCH;
END;
GO
/* Initial manager is created by DBA only. Supply an application-generated password hash. */
CREATE PROCEDURE dbo.SP_BootstrapManager @Name nvarchar(150),@Username nvarchar(100),@PasswordHash varchar(255)
AS
BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 BEGIN TRY
  BEGIN TRAN;
  IF EXISTS(SELECT 1 FROM dbo.Users WITH(UPDLOCK,HOLDLOCK)) THROW 50008,'Bootstrap requires an empty users table.',1;
  DECLARE @RoleID int=(SELECT RoleID FROM dbo.Roles WHERE Name='InventoryManager'),@ID int;
  INSERT dbo.Users(Name,Username,PasswordHash,RoleID) VALUES(@Name,@Username,@PasswordHash,@RoleID);
  SET @ID=CONVERT(int,SCOPE_IDENTITY());
  INSERT dbo.AuditLogs(ActorID,EntityType,EntityID,Action) VALUES(@ID,'User',@ID,'BootstrapManager');
  COMMIT;
  SELECT PublicID,Username FROM dbo.Users WHERE UserID=@ID;
 END TRY BEGIN CATCH IF XACT_STATE()<>0 ROLLBACK; THROW; END CATCH;
END;
GO
/* Authentication procedures are server-internal. DAL verifies password using a modern KDF
   (e.g. ASP.NET Core PasswordHasher); hash refresh tokens using SHA-256 over high-entropy random tokens.
   Never expose PasswordHash/TokenHash to the HTTP client or log them. */
CREATE PROCEDURE api.SP_Auth_GetCredentials @Username nvarchar(100)
AS
BEGIN
 SET NOCOUNT ON;
 SELECT u.PublicID,u.Username,u.PasswordHash,r.Name AS Role FROM dbo.Users u JOIN dbo.Roles r ON r.RoleID=u.RoleID WHERE u.Username=@Username AND u.IsActive=1;
END;
GO
CREATE PROCEDURE api.SP_Auth_CreateSession @UserPublicID varchar(32),@TokenHash char(64),@ExpiresAt datetime2(3)
AS
BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 IF @@TRANCOUNT<>0 THROW 50009,'Call without an ambient transaction.',1;
 BEGIN TRY
  BEGIN TRAN;
  DECLARE @U int,@Now datetime2(3)=SYSUTCDATETIME(),@ID bigint;
  SELECT @U=UserID FROM dbo.Users WITH(UPDLOCK) WHERE PublicID=@UserPublicID AND IsActive=1;
  IF @U IS NULL OR @ExpiresAt IS NULL OR @ExpiresAt<=@Now OR @ExpiresAt>DATEADD(day,7,@Now) THROW 50001,'Invalid session.',1;
  INSERT dbo.RefreshTokens(UserID,TokenHash,CreatedAt,ExpiresAt) VALUES(@U,@TokenHash,@Now,@ExpiresAt); SET @ID=CONVERT(bigint,SCOPE_IDENTITY());
  INSERT dbo.AuditLogs(ActorID,EntityType,EntityID,Action) VALUES(@U,'RefreshToken',@ID,'CreateSession');
  COMMIT;
 END TRY BEGIN CATCH IF XACT_STATE()<>0 ROLLBACK; THROW; END CATCH;
END;
GO
CREATE PROCEDURE api.SP_Auth_RotateSession @OldTokenHash char(64),@NewTokenHash char(64),@NewExpiresAt datetime2(3)
AS
BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 IF @@TRANCOUNT<>0 THROW 50009,'Call without an ambient transaction.',1;
 BEGIN TRY
  BEGIN TRAN;
  DECLARE @U int,@ID bigint,@Now datetime2(3)=SYSUTCDATETIME(),@PublicID varchar(32),@Role varchar(30),@Session uniqueidentifier,@RotatedAt datetime2(3),@RevokedAt datetime2(3),@OldExpiresAt datetime2(3);
  SELECT @U=UserID FROM dbo.RefreshTokens WHERE TokenHash=@OldTokenHash;
  SELECT @PublicID=u.PublicID,@Role=r.Name FROM dbo.Users u WITH(UPDLOCK) JOIN dbo.Roles r ON r.RoleID=u.RoleID WHERE u.UserID=@U AND u.IsActive=1;
  SET @Now=SYSUTCDATETIME();
  IF @PublicID IS NULL OR @NewExpiresAt IS NULL OR @NewExpiresAt<=@Now OR @NewExpiresAt>DATEADD(day,7,@Now) THROW 50001,'Invalid session.',1;
  SELECT @ID=TokenID,@Session=SessionID,@RotatedAt=RotatedAt,@RevokedAt=RevokedAt,@OldExpiresAt=ExpiresAt
  FROM dbo.RefreshTokens WITH(UPDLOCK) WHERE TokenHash=@OldTokenHash AND UserID=@U;
  IF @ID IS NULL THROW 50001,'Invalid or revoked session.',1;
  IF @RotatedAt IS NOT NULL
  BEGIN
   -- Commit revocation before returning an authentication error; a rollback would undo protection.
   UPDATE dbo.RefreshTokens SET RevokedAt=@Now WHERE UserID=@U AND SessionID=@Session AND RevokedAt IS NULL;
   IF @@ROWCOUNT>0 INSERT dbo.AuditLogs(ActorID,EntityType,EntityID,Action) VALUES(@U,'RefreshToken',@ID,'RefreshTokenReuse');
   COMMIT;
   THROW 50001,'Invalid or revoked session.',1;
  END;
  IF @RevokedAt IS NOT NULL OR @OldExpiresAt<=@Now THROW 50001,'Invalid or revoked session.',1;
  UPDATE dbo.RefreshTokens SET RevokedAt=@Now,RotatedAt=@Now WHERE TokenID=@ID;
  INSERT dbo.RefreshTokens(UserID,SessionID,TokenHash,CreatedAt,ExpiresAt) VALUES(@U,@Session,@NewTokenHash,@Now,@NewExpiresAt);
  INSERT dbo.AuditLogs(ActorID,EntityType,EntityID,Action) VALUES(@U,'RefreshToken',@ID,'RotateSession');
  COMMIT;
  SELECT @PublicID AS UserPublicID,@Role AS Role;
 END TRY BEGIN CATCH IF XACT_STATE()<>0 ROLLBACK; THROW; END CATCH;
END;
GO
CREATE PROCEDURE api.SP_Auth_RevokeSession @UserPublicID varchar(32),@TokenHash char(64)
AS
BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 IF @@TRANCOUNT<>0 THROW 50009,'Call without an ambient transaction.',1;
 BEGIN TRY
  BEGIN TRAN;
  DECLARE @U int,@ID bigint,@Session uniqueidentifier;
  SELECT @U=UserID FROM dbo.Users WITH(UPDLOCK) WHERE PublicID=@UserPublicID;
  SELECT @ID=TokenID,@Session=SessionID FROM dbo.RefreshTokens WITH(UPDLOCK) WHERE UserID=@U AND TokenHash=@TokenHash;
  IF @ID IS NOT NULL BEGIN
   UPDATE dbo.RefreshTokens SET RevokedAt=SYSUTCDATETIME() WHERE UserID=@U AND SessionID=@Session AND RevokedAt IS NULL;
   IF @@ROWCOUNT>0 INSERT dbo.AuditLogs(ActorID,EntityType,EntityID,Action) VALUES(@U,'RefreshToken',@ID,'RevokeSession');
  END;
  COMMIT;
 END TRY BEGIN CATCH IF XACT_STATE()<>0 ROLLBACK; THROW; END CATCH;
END;
GO
/* Read operations: Viewers have global read-only access; operators are warehouse-scoped. */
CREATE PROCEDURE api.SP_Inventory_List @ActorPublicID varchar(32),@WarehousePublicID varchar(32)=NULL,@ProductPublicID varchar(32)=NULL,@Offset int=0,@PageSize int=50
AS
BEGIN
 SET NOCOUNT ON;
 DECLARE @ActorID int;
 EXEC dbo.SP_Actor_Resolve @ActorPublicID,0,0,@ActorID OUTPUT;
 IF @Offset<0 OR @PageSize NOT BETWEEN 1 AND 200 OR @Offset IS NULL OR @PageSize IS NULL THROW 50002,'Invalid page.',1;
 SELECT v.* FROM dbo.vInventory v JOIN dbo.Warehouses w ON w.PublicID=v.WarehousePublicID
 WHERE (@WarehousePublicID IS NULL OR v.WarehousePublicID=@WarehousePublicID) AND (@ProductPublicID IS NULL OR v.ProductPublicID=@ProductPublicID)
 AND EXISTS(SELECT 1 FROM dbo.Users u JOIN dbo.Roles r ON r.RoleID=u.RoleID WHERE u.UserID=@ActorID AND u.IsActive=1 AND (r.Name IN ('InventoryManager','Viewer') OR EXISTS(SELECT 1 FROM dbo.UserWarehouses x WHERE x.UserID=u.UserID AND x.WarehouseID=w.WarehouseID)))
 ORDER BY v.InventoryPublicID OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY;
END;
GO
CREATE PROCEDURE api.SP_InventoryMovements_List @ActorPublicID varchar(32),@WarehousePublicID varchar(32)=NULL,@ProductPublicID varchar(32)=NULL,@FromUtc datetime2(3)=NULL,@ToUtc datetime2(3)=NULL,@Offset int=0,@PageSize int=50
AS
BEGIN
 SET NOCOUNT ON;
 DECLARE @ActorID int;
 EXEC dbo.SP_Actor_Resolve @ActorPublicID,0,0,@ActorID OUTPUT;
 IF @Offset<0 OR @PageSize NOT BETWEEN 1 AND 200 OR @Offset IS NULL OR @PageSize IS NULL OR (@FromUtc IS NOT NULL AND @ToUtc IS NOT NULL AND @FromUtc>=@ToUtc) THROW 50002,'Invalid filter.',1;
 SELECT m.PublicID,p.PublicID ProductPublicID,w.PublicID WarehousePublicID,m.MovementType,m.Quantity,m.OperationReference,m.Reason,m.CreatedAt,u.PublicID ActorPublicID,r.PublicID ReservationPublicID,t.PublicID TransferPublicID
 FROM dbo.InventoryMovements m JOIN dbo.Inventory i ON i.InventoryID=m.InventoryID JOIN dbo.Products p ON p.ProductID=i.ProductID JOIN dbo.Warehouses w ON w.WarehouseID=i.WarehouseID JOIN dbo.Users u ON u.UserID=m.ActorID LEFT JOIN dbo.Reservations r ON r.ReservationID=m.ReservationID LEFT JOIN dbo.TransferItems ti ON ti.TransferItemID=m.TransferItemID LEFT JOIN dbo.Transfers t ON t.TransferID=ti.TransferID
 WHERE (@WarehousePublicID IS NULL OR w.PublicID=@WarehousePublicID) AND (@ProductPublicID IS NULL OR p.PublicID=@ProductPublicID) AND (@FromUtc IS NULL OR m.CreatedAt>=@FromUtc) AND (@ToUtc IS NULL OR m.CreatedAt<@ToUtc)
 AND EXISTS(SELECT 1 FROM dbo.Users a JOIN dbo.Roles ar ON ar.RoleID=a.RoleID WHERE a.UserID=@ActorID AND a.IsActive=1 AND (ar.Name IN ('InventoryManager','Viewer') OR EXISTS(SELECT 1 FROM dbo.UserWarehouses x WHERE x.UserID=a.UserID AND x.WarehouseID=i.WarehouseID)))
 ORDER BY m.CreatedAt DESC,m.MovementID DESC OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY;
END;
GO
CREATE PROCEDURE api.SP_Reservations_List @ActorPublicID varchar(32),@Status varchar(12)=NULL,@Offset int=0,@PageSize int=50
AS
BEGIN
 SET NOCOUNT ON;
 DECLARE @ActorID int;
 EXEC dbo.SP_Actor_Resolve @ActorPublicID,0,0,@ActorID OUTPUT;
 IF @Offset IS NULL OR @Offset<0 OR @PageSize IS NULL OR @PageSize NOT BETWEEN 1 AND 200 THROW 50002,'Invalid page.',1;
 SELECT r.PublicID,i.PublicID InventoryPublicID,p.PublicID ProductPublicID,w.PublicID WarehousePublicID,rw.PublicID RequestingWarehousePublicID,r.OrderReference,r.Quantity,r.Status,r.CreatedAt,r.ResolvedAt,ub.PublicID ReservedByPublicID,ur.PublicID ResolvedByPublicID
 FROM dbo.Reservations r JOIN dbo.Inventory i ON i.InventoryID=r.InventoryID JOIN dbo.Products p ON p.ProductID=i.ProductID JOIN dbo.Warehouses w ON w.WarehouseID=i.WarehouseID LEFT JOIN dbo.Warehouses rw ON rw.WarehouseID=r.RequestingWarehouseID JOIN dbo.Users ub ON ub.UserID=r.ReservedBy LEFT JOIN dbo.Users ur ON ur.UserID=r.ResolvedBy
 WHERE (@Status IS NULL OR r.Status=@Status) AND EXISTS(SELECT 1 FROM dbo.Users a JOIN dbo.Roles ar ON ar.RoleID=a.RoleID WHERE a.UserID=@ActorID AND a.IsActive=1 AND (ar.Name IN ('InventoryManager','Viewer') OR EXISTS(SELECT 1 FROM dbo.UserWarehouses x WHERE x.UserID=a.UserID AND x.WarehouseID=i.WarehouseID)))
 ORDER BY r.CreatedAt DESC,r.ReservationID DESC OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY;
END;
GO
CREATE PROCEDURE api.SP_Transfers_Get @ActorPublicID varchar(32),@TransferPublicID varchar(32)
AS
BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 IF @@TRANCOUNT<>0 THROW 50009,'Call without an ambient transaction.',1;
 BEGIN TRY
  BEGIN TRAN;
 DECLARE @ActorID int,@T int,@S int,@D int;
 EXEC dbo.SP_Actor_Resolve @ActorPublicID,0,0,@ActorID OUTPUT;
 SELECT @T=TransferID,@S=SourceWarehouseID,@D=DestinationWarehouseID FROM dbo.Transfers WITH(HOLDLOCK) WHERE PublicID=@TransferPublicID;
 IF @T IS NULL THROW 50006,'Transfer not found.',1;
 IF NOT EXISTS(SELECT 1 FROM dbo.Users u JOIN dbo.Roles r ON r.RoleID=u.RoleID WHERE u.UserID=@ActorID AND u.IsActive=1 AND (r.Name IN ('InventoryManager','Viewer') OR EXISTS(SELECT 1 FROM dbo.UserWarehouses x WITH(HOLDLOCK) WHERE x.UserID=u.UserID AND x.WarehouseID IN (@S,@D)))) THROW 50001,'Access denied.',1;
 SELECT t.PublicID,s.PublicID SourceWarehousePublicID,d.PublicID DestinationWarehousePublicID,t.Status,t.CreatedAt,t.SentAt,t.ReceivedAt,c.PublicID CreatedByPublicID,su.PublicID SentByPublicID,ru.PublicID ReceivedByPublicID FROM dbo.Transfers t JOIN dbo.Warehouses s ON s.WarehouseID=t.SourceWarehouseID JOIN dbo.Warehouses d ON d.WarehouseID=t.DestinationWarehouseID JOIN dbo.Users c ON c.UserID=t.CreatedBy LEFT JOIN dbo.Users su ON su.UserID=t.SentBy LEFT JOIN dbo.Users ru ON ru.UserID=t.ReceivedBy WHERE t.TransferID=@T;
 SELECT p.PublicID ProductPublicID,p.SKU,p.Name,ti.SentQuantity,ti.ReceivedQuantity,ti.SentQuantity-ti.ReceivedQuantity AS OutstandingQuantity FROM dbo.TransferItems ti JOIN dbo.Products p ON p.ProductID=ti.ProductID WHERE ti.TransferID=@T ORDER BY p.SKU;
  COMMIT;
 END TRY BEGIN CATCH IF XACT_STATE()<>0 ROLLBACK; THROW; END CATCH;
END;
GO
CREATE PROCEDURE api.SP_Catalog_List @ActorPublicID varchar(32)
AS
BEGIN
 SET NOCOUNT ON;
 DECLARE @ActorID int;
 EXEC dbo.SP_Actor_Resolve @ActorPublicID,0,0,@ActorID OUTPUT;
 SELECT Code,Name FROM dbo.Cities ORDER BY Name;
 SELECT PublicID,SKU,Name,Description,IsActive FROM dbo.Products ORDER BY Name;
 SELECT w.PublicID,w.Code,w.Name,c.Code CityCode,w.Address,w.CapacityM2,w.IsActive FROM dbo.Warehouses w JOIN dbo.Cities c ON c.CityID=w.CityID WHERE EXISTS(SELECT 1 FROM dbo.Users u JOIN dbo.Roles r ON r.RoleID=u.RoleID WHERE u.UserID=@ActorID AND u.IsActive=1 AND (r.Name IN ('InventoryManager','Viewer') OR EXISTS(SELECT 1 FROM dbo.UserWarehouses x WHERE x.UserID=u.UserID AND x.WarehouseID=w.WarehouseID))) ORDER BY w.Name;
END;
GO
/* Security boundary: do not add the application principal to db_owner or db_datawriter.
   Ownership chaining permits controlled procedures to write their base tables. */
CREATE ROLE StockFlowApp AUTHORIZATION dbo;
GRANT EXECUTE ON SCHEMA::api TO StockFlowApp;
DENY SELECT,INSERT,UPDATE,DELETE ON SCHEMA::dbo TO StockFlowApp;
DENY EXECUTE ON SCHEMA::dbo TO StockFlowApp;
GO
-- Provision an external login / database user separately, then:
-- ALTER ROLE StockFlowApp ADD MEMBER [YourAppDatabaseUser];
-- EXEC dbo.SP_BootstrapManager @Name=N'...', @Username=N'...', @PasswordHash='APPLICATION_GENERATED_HASH';
-- Never run the application as sa or db_owner.
