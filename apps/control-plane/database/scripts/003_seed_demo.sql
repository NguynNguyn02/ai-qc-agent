-- Dữ liệu demo cục bộ: một project và môi trường trỏ tới mock shop trong docker-compose.
-- KHÔNG dùng domain thật. Môi trường thật thêm qua API (Admin) sau khi DevOps duyệt allowlist.
IF NOT EXISTS (SELECT 1 FROM dbo.QcProject WHERE Id = '11111111-1111-1111-1111-111111111111')
    INSERT INTO dbo.QcProject (Id, TenantId, Name, Description)
    VALUES ('11111111-1111-1111-1111-111111111111', N'local', N'Demo shop', N'Project mẫu chạy journey ORDER-001 trên mock shop');
GO
IF NOT EXISTS (SELECT 1 FROM dbo.QcEnvironment WHERE Id = '22222222-2222-2222-2222-222222222222')
    INSERT INTO dbo.QcEnvironment (Id, ProjectId, Name, BaseUrl, AllowedHosts, AllowWrite)
    VALUES ('22222222-2222-2222-2222-222222222222', '11111111-1111-1111-1111-111111111111',
            N'local-mock', N'http://mock-shop:3000', N'mock-shop:3000', 1);
GO
IF NOT EXISTS (SELECT 1 FROM dbo.QcEnvironment WHERE Id = '33333333-3333-3333-3333-333333333333')
    INSERT INTO dbo.QcEnvironment (Id, ProjectId, Name, BaseUrl, AllowedHosts, AllowWrite)
    VALUES ('33333333-3333-3333-3333-333333333333', '11111111-1111-1111-1111-111111111111',
            N'local-mock-buggy', N'http://mock-shop-buggy:3000', N'mock-shop-buggy:3000', 1);
GO
