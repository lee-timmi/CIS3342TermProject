-- Saves one day (0 = Sunday ... 6 = Saturday): updates the row if it exists, otherwise adds it.
CREATE PROCEDURE TP_SaveRestaurantHours
    @RestaurantID INT,
    @DayOfWeek TINYINT,
    @IsClosed BIT,
    @OpenTime TIME,
    @CloseTime TIME
AS
BEGIN
    IF EXISTS (SELECT 1 FROM TP_RestaurantHours WHERE RestaurantID = @RestaurantID AND DayOfWeek = @DayOfWeek)
        UPDATE TP_RestaurantHours
        SET IsClosed = @IsClosed, OpenTime = @OpenTime, CloseTime = @CloseTime
        WHERE RestaurantID = @RestaurantID AND DayOfWeek = @DayOfWeek;
    ELSE
        INSERT INTO TP_RestaurantHours (RestaurantID, DayOfWeek, IsClosed, OpenTime, CloseTime)
        VALUES (@RestaurantID, @DayOfWeek, @IsClosed, @OpenTime, @CloseTime);
END;
GO
