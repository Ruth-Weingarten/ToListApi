-- Creates the ToDo tables in an existing (empty) database.
-- Run this on the cloud database (CleverCloud) after selecting it.
-- Table names are lowercase on purpose: on Linux servers MySQL table names
-- are case-sensitive, and the code (ToDoDbContext.cs) expects "items" and "users".

CREATE TABLE IF NOT EXISTS items (
    Id INT NOT NULL AUTO_INCREMENT,
    Name VARCHAR(100) NULL,
    IsComplete TINYINT(1) NULL,
    PRIMARY KEY (Id)
) DEFAULT CHARSET = utf8mb4 COLLATE = utf8mb4_0900_ai_ci;

CREATE TABLE IF NOT EXISTS users (
    Id INT NOT NULL AUTO_INCREMENT,
    Username VARCHAR(100) NOT NULL,
    Password VARCHAR(255) NOT NULL,
    PRIMARY KEY (Id),
    UNIQUE KEY Username (Username)
) DEFAULT CHARSET = utf8mb4 COLLATE = utf8mb4_0900_ai_ci;
