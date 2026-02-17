-- ============================================
-- Medical Provider Directory - SQL Server Schema
-- Run this script to create all tables manually
-- (Alternatively, use EF Core migrations)
-- ============================================

-- Users table (admin accounts)
IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'Users')
CREATE TABLE Users (
    Id INT IDENTITY(1,1) PRIMARY KEY,
    Email NVARCHAR(255) NOT NULL,
    PasswordHash NVARCHAR(255) NOT NULL,
    Role NVARCHAR(50) NOT NULL DEFAULT 'admin' CHECK (Role IN ('admin', 'reviewer', 'super_admin')),
    Name NVARCHAR(255) NULL,
    CreatedAt DATETIME2 NOT NULL DEFAULT GETUTCDATE(),
    UpdatedAt DATETIME2 NOT NULL DEFAULT GETUTCDATE(),
    CONSTRAINT UQ_Users_Email UNIQUE (Email)
);

-- Specialties reference table
IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'Specialties')
CREATE TABLE Specialties (
    Id INT IDENTITY(1,1) PRIMARY KEY,
    [Key] NVARCHAR(50) NOT NULL,
    Name NVARCHAR(100) NOT NULL,
    Description NVARCHAR(MAX) NULL,
    Icon NVARCHAR(10) NULL,
    Setting NVARCHAR(MAX) NULL,
    Props NVARCHAR(MAX) NULL,
    Colors NVARCHAR(MAX) NULL,
    Mood NVARCHAR(MAX) NULL,
    CreatedAt DATETIME2 NOT NULL DEFAULT GETUTCDATE(),
    CONSTRAINT UQ_Specialties_Key UNIQUE ([Key])
);

-- Providers table
IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'Providers')
CREATE TABLE Providers (
    Id INT IDENTITY(1,1) PRIMARY KEY,
    Npi NVARCHAR(10) NOT NULL,
    EntityType INT NOT NULL DEFAULT 1 CHECK (EntityType IN (1, 2)),
    FirstName NVARCHAR(100) NULL,
    MiddleName NVARCHAR(100) NULL,
    LastName NVARCHAR(200) NOT NULL,
    Credentials NVARCHAR(100) NULL,
    OrganizationName NVARCHAR(300) NULL,
    SexCode NCHAR(1) DEFAULT 'U',
    TaxonomyCode NVARCHAR(20) NULL,
    SpecialtyGroup NVARCHAR(50) DEFAULT 'PRIMARY_CARE',
    AddressLine1 NVARCHAR(200) NULL,
    AddressLine2 NVARCHAR(200) NULL,
    City NVARCHAR(100) NULL,
    State NCHAR(2) NULL,
    Zip NVARCHAR(10) NULL,
    Phone NVARCHAR(20) NULL,
    Status NVARCHAR(20) DEFAULT 'active' CHECK (Status IN ('active', 'inactive', 'published')),
    HasApprovedImage BIT DEFAULT 0,
    CreatedAt DATETIME2 NOT NULL DEFAULT GETUTCDATE(),
    UpdatedAt DATETIME2 NOT NULL DEFAULT GETUTCDATE(),
    CONSTRAINT UQ_Providers_Npi UNIQUE (Npi)
);

-- Image prompts table
IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'ImagePrompts')
CREATE TABLE ImagePrompts (
    Id INT IDENTITY(1,1) PRIMARY KEY,
    Npi NVARCHAR(10) NOT NULL,
    Template NVARCHAR(50) DEFAULT 'friendly_cartoon_v1',
    SpecialtyGroup NVARCHAR(50) NULL,
    PromptText NVARCHAR(MAX) NOT NULL,
    NegativePrompt NVARCHAR(MAX) NULL,
    Metadata NVARCHAR(MAX) NULL,
    Status NVARCHAR(20) DEFAULT 'pending' CHECK (Status IN ('pending', 'approved', 'rejected', 'edited')),
    ReviewedBy INT NULL,
    ReviewedAt DATETIME2 NULL,
    Notes NVARCHAR(MAX) NULL,
    CreatedAt DATETIME2 NOT NULL DEFAULT GETUTCDATE(),
    UpdatedAt DATETIME2 NOT NULL DEFAULT GETUTCDATE(),
    CONSTRAINT FK_ImagePrompts_Provider FOREIGN KEY (Npi) REFERENCES Providers(Npi) ON DELETE CASCADE,
    CONSTRAINT FK_ImagePrompts_Reviewer FOREIGN KEY (ReviewedBy) REFERENCES Users(Id) ON DELETE SET NULL
);

-- Provider images table
IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'ProviderImages')
CREATE TABLE ProviderImages (
    Id INT IDENTITY(1,1) PRIMARY KEY,
    Npi NVARCHAR(10) NOT NULL,
    [FileName] NVARCHAR(255) NOT NULL,
    OriginalFileName NVARCHAR(255) NULL,
    FilePath NVARCHAR(500) NOT NULL,
    FileSize BIGINT NULL,
    MimeType NVARCHAR(50) NULL,
    Width INT NULL,
    Height INT NULL,
    Status NVARCHAR(20) DEFAULT 'pending' CHECK (Status IN ('pending', 'approved', 'rejected', 'published')),
    IsPrimary BIT DEFAULT 0,
    ReviewedBy INT NULL,
    ReviewedAt DATETIME2 NULL,
    Notes NVARCHAR(MAX) NULL,
    CreatedAt DATETIME2 NOT NULL DEFAULT GETUTCDATE(),
    UpdatedAt DATETIME2 NOT NULL DEFAULT GETUTCDATE(),
    CONSTRAINT FK_ProviderImages_Provider FOREIGN KEY (Npi) REFERENCES Providers(Npi) ON DELETE CASCADE,
    CONSTRAINT FK_ProviderImages_Reviewer FOREIGN KEY (ReviewedBy) REFERENCES Users(Id) ON DELETE SET NULL
);

-- Audit log table
IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'AuditLog')
CREATE TABLE AuditLog (
    Id INT IDENTITY(1,1) PRIMARY KEY,
    UserId INT NULL,
    Action NVARCHAR(100) NOT NULL,
    EntityType NVARCHAR(50) NULL,
    EntityId NVARCHAR(50) NULL,
    Details NVARCHAR(MAX) NULL,
    IpAddress NVARCHAR(45) NULL,
    CreatedAt DATETIME2 NOT NULL DEFAULT GETUTCDATE(),
    CONSTRAINT FK_AuditLog_User FOREIGN KEY (UserId) REFERENCES Users(Id) ON DELETE SET NULL
);

-- Settings table
IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'Settings')
CREATE TABLE Settings (
    [Key] NVARCHAR(100) PRIMARY KEY,
    Value NVARCHAR(MAX) NULL,
    Description NVARCHAR(MAX) NULL,
    UpdatedAt DATETIME2 NOT NULL DEFAULT GETUTCDATE()
);

-- ============================================
-- Indexes for performance
-- ============================================
CREATE NONCLUSTERED INDEX IX_Providers_SpecialtyGroup ON Providers(SpecialtyGroup);
CREATE NONCLUSTERED INDEX IX_Providers_State ON Providers(State);
CREATE NONCLUSTERED INDEX IX_Providers_City ON Providers(City);
CREATE NONCLUSTERED INDEX IX_Providers_Status ON Providers(Status);
CREATE NONCLUSTERED INDEX IX_ImagePrompts_Npi ON ImagePrompts(Npi);
CREATE NONCLUSTERED INDEX IX_ImagePrompts_Status ON ImagePrompts(Status);
CREATE NONCLUSTERED INDEX IX_ProviderImages_Npi ON ProviderImages(Npi);
CREATE NONCLUSTERED INDEX IX_ProviderImages_Status ON ProviderImages(Status);
CREATE NONCLUSTERED INDEX IX_AuditLog_UserId ON AuditLog(UserId);
CREATE NONCLUSTERED INDEX IX_AuditLog_Action ON AuditLog(Action);

-- Full-text catalog and index for search (optional - requires Full-Text Search feature)
-- Uncomment if SQL Server Full-Text Search is installed:
-- CREATE FULLTEXT CATALOG ProviderCatalog AS DEFAULT;
-- CREATE FULLTEXT INDEX ON Providers(FirstName, LastName, OrganizationName, City, State, SpecialtyGroup) KEY INDEX UQ_Providers_Npi ON ProviderCatalog;

GO
PRINT 'Schema created successfully.';
