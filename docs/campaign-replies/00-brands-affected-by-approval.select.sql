-- Product database. Read only. Brands the approval rule affects: a brand whose Status is Pending or Rejected can no longer
-- post a promotion or book. Brands with no status, Approved, or any other status (e.g. Active) are not affected.
SELECT Id, OrganizationId, BrandName, Phone, Status, CreatedAt
FROM dbo.Brand
WHERE Status IN (N'Pending', N'Rejected')
ORDER BY OrganizationId, Id;
-- To let them work again without going through Admin approval: UPDATE dbo.Brand SET Status = N'Approved' WHERE Id IN (...);
