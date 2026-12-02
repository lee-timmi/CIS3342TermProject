-- Adds one menu item, only if this rep owns the restaurant. Returns the new MenuItemID, or 0 if it wasn't added.
CREATE PROCEDURE TP_AddMenuItem
    @RestaurantID INT,
    @RepresentativeUserID INT,
    @Section VARCHAR(100),
    @ItemName VARCHAR(150),
    @Description VARCHAR(500),
    @Price DECIMAL(6, 2)
AS
BEGIN
    INSERT INTO TP_MenuItems (RestaurantID, Section, ItemName, Description, Price, Source)
    SELECT RestaurantID, @Section, @ItemName, @Description, @Price, 'Rep'
    FROM TP_Restaurants
    WHERE RestaurantID = @RestaurantID AND RepresentativeUserID = @RepresentativeUserID;

    IF @@ROWCOUNT = 0
        SELECT 0 AS NewMenuItemID;
    ELSE
        SELECT CAST(SCOPE_IDENTITY() AS INT) AS NewMenuItemID;
END;
GO
