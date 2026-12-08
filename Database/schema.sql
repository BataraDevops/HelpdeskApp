-- Struktur database Helpdesk.
-- Aplikasi menjalankan file ini otomatis saat pertama kali start.
-- Boleh juga dijalankan manual di MySQL Workbench.
CREATE DATABASE IF NOT EXISTS helpdesk_db CHARACTER SET utf8mb4;
USE helpdesk_db;

CREATE TABLE IF NOT EXISTS Roles (
    Id    INT         NOT NULL PRIMARY KEY,
    Name  VARCHAR(20) NOT NULL UNIQUE
);

CREATE TABLE IF NOT EXISTS Users (
    Id             INT          NOT NULL AUTO_INCREMENT PRIMARY KEY,
    Name           VARCHAR(100) NOT NULL,
    Email          VARCHAR(150) NOT NULL UNIQUE,
    Phone          VARCHAR(20)  NULL,
    Division       VARCHAR(100) NULL,
    PasswordHash   VARCHAR(255) NOT NULL,
    RoleId         INT          NOT NULL,
    IsActive       BOOLEAN      NOT NULL DEFAULT TRUE,
    SecurityStamp  CHAR(32)     NOT NULL,
    CreatedAt      DATETIME     NOT NULL,
    CONSTRAINT FK_Users_Roles FOREIGN KEY (RoleId) REFERENCES Roles (Id)
);

CREATE TABLE IF NOT EXISTS Categories (
    Id           INT          NOT NULL AUTO_INCREMENT PRIMARY KEY,
    Name         VARCHAR(50)  NOT NULL UNIQUE,
    Description  VARCHAR(200) NULL
);

CREATE TABLE IF NOT EXISTS Tickets (
    Id               INT          NOT NULL AUTO_INCREMENT PRIMARY KEY,
    Title            VARCHAR(150) NOT NULL,
    Description      TEXT         NOT NULL,
    Location         VARCHAR(150) NOT NULL DEFAULT '',
    CategoryId       INT          NOT NULL,
    Priority         VARCHAR(10)  NOT NULL,
    Status           VARCHAR(15)  NOT NULL,
    ReporterId       INT          NOT NULL,
    TechnicianId     INT          NULL,
    ProblemPhoto     VARCHAR(100) NULL,
    ResolutionNote   TEXT         NULL,
    ResolutionPhoto  VARCHAR(100) NULL,
    CreatedAt        DATETIME     NOT NULL,
    UpdatedAt        DATETIME     NOT NULL,
    ResolvedAt       DATETIME     NULL,
    ConfirmedAt      DATETIME     NULL,
    CONSTRAINT FK_Tickets_Categories FOREIGN KEY (CategoryId)   REFERENCES Categories (Id),
    CONSTRAINT FK_Tickets_Reporter   FOREIGN KEY (ReporterId)   REFERENCES Users (Id),
    CONSTRAINT FK_Tickets_Technician FOREIGN KEY (TechnicianId) REFERENCES Users (Id),
    CONSTRAINT CK_Tickets_Priority CHECK (Priority IN ('Low', 'Medium', 'High')),
    CONSTRAINT CK_Tickets_Status   CHECK (Status IN ('Open', 'In Progress', 'Resolved'))
);

CREATE TABLE IF NOT EXISTS TicketHistories (
    Id         INT           NOT NULL AUTO_INCREMENT PRIMARY KEY,
    TicketId   INT           NOT NULL,
    UserId     INT           NOT NULL,
    Message    VARCHAR(1000) NOT NULL,
    IsComment  BOOLEAN       NOT NULL DEFAULT FALSE,
    CreatedAt  DATETIME      NOT NULL,
    CONSTRAINT FK_Histories_Tickets FOREIGN KEY (TicketId) REFERENCES Tickets (Id) ON DELETE CASCADE,
    CONSTRAINT FK_Histories_Users   FOREIGN KEY (UserId)   REFERENCES Users (Id)
);
