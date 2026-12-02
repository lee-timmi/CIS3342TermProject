-- Saves one restaurant photo. A new Logo or Profile photo replaces the old one; Gallery photos add up.
-- Came from Project 2: AddRestaurantImage.
CREATE PROCEDURE TP_AddRestaurantPhoto
    @RestaurantID INT,
    @ImageData VARBINARY(MAX),
    @ImageContentType VARCHAR(50),
    @Caption VARCHAR(200),
    @ImageCategory VARCHAR(20)
AS
BEGIN
    BEGIN TRY
        BEGIN TRANSACTION;

        IF @ImageCategory IN ('Logo', 'Profile')
            DELETE FROM TP_RestaurantPhotos
            WHERE RestaurantID = @RestaurantID AND ImageCategory = @ImageCategory;

        INSERT INTO TP_RestaurantPhotos (RestaurantID, ImageData, ImageContentType, Caption, ImageCategory)
        VALUES (@RestaurantID, @ImageData, @ImageContentType, @Caption, @ImageCategory);

        COMMIT TRANSACTION;
    END TRY
    BEGIN CATCH
        ROLLBACK TRANSACTION;
    END CATCH
END;
GO
