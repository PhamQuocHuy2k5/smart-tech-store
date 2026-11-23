/* OPTIONAL SYNTHETIC DEMO SERIES. NOT REAL SALES AND NOT EVIDENCE OF MODEL ACCURACY.
   Only use in an isolated development database. 26 weekly observations for one seeded SKU.
   Run after Demo:Seed=true has created products and database. */
DECLARE @VariantId INT = (SELECT TOP 1 Id FROM ProductVariants WHERE SKU = 'LAPTOP-HOC-TAP-PRO-14');
IF @VariantId IS NULL THROW 50001, 'Seeded demo variant not found', 1;
DECLARE @i INT = 0;
WHILE @i < 26
BEGIN
    DECLARE @day DATE = DATEADD(DAY, @i*7, '2025-11-03');
    IF NOT EXISTS(SELECT 1 FROM DailySales WHERE VariantId=@VariantId AND CAST(DateUtc AS DATE)=@day)
        INSERT INTO DailySales(VariantId,DateUtc,Units,Revenue,Stockout)
        VALUES(@VariantId,@day, 6+(@i%5)+(@i/8), (6+(@i%5)+(@i/8))*18990000,0);
    SET @i+=1;
END;
PRINT 'Generated 26 weekly SYNTHETIC observations. Do not mix with real sales in evaluation.';
