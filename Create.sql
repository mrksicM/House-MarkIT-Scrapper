-- 1. Create the database
CREATE DATABASE RealEstateDB;
GO

-- 2. Switch to the new database
USE RealEstateDB;
GO

-- 3. Create the RealEstates table
CREATE TABLE RealEstates (
    Id INT IDENTITY(1,1) PRIMARY KEY,          -- auto-increment PK
    Code NVARCHAR(50) NOT NULL UNIQUE,         -- site identifier (Šifra)
    City NVARCHAR(100) NULL,
    Neighborhood NVARCHAR(100) NULL,
    Price DECIMAL(18,2) NOT NULL,
    Size DECIMAL(18,2) NOT NULL,
    Source NVARCHAR(500) NULL,                 -- detail page URL
    ScrapeDate DATETIME2 NOT NULL,             -- when scraped
    TimeFrame NVARCHAR(10) NULL,               -- "3d", "7d", "30d"
    PostedDateEstimate DATETIME2 NULL,         -- approximate posting date
    RemovedDate DATETIME2 NULL                 -- when listing disappeared
);
GO

-- 4. Optional: Indexes for faster queries
CREATE INDEX IX_RealEstates_City ON RealEstates(City);
CREATE INDEX IX_RealEstates_Neighborhood ON RealEstates(Neighborhood);
CREATE INDEX IX_RealEstates_Price ON RealEstates(Price);

TRUNCATE TABLE RealEstates;
-- or, if you want to keep identity values reset:
-- DELETE FROM RealEstates;
-- DBCC CHECKIDENT ('RealEstates', RESEED, 0);

