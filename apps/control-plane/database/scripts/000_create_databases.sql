-- Tạo database chính và database event store (chạy trên master).
IF DB_ID(N'AiQc') IS NULL CREATE DATABASE AiQc;
GO
IF DB_ID(N'AiQc_Events') IS NULL CREATE DATABASE AiQc_Events;
GO
