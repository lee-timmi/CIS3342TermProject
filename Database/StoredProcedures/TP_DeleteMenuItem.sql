-- Deletes one menu item, only if it is on this rep's restaurant.
CREATE PROCEDURE TP_DeleteMenuItem
    @MenuItemID INT,
    @RepresentativeUserID INT
AS
BEGIN
    DELETE m
    FROM TP_MenuItems m
    JOIN TP_Restaurants r ON r.RestaurantID = m.RestaurantID
    WHERE m.MenuItemID = @MenuItemID
      AND r.RepresentativeUserID = @RepresentativeUserID;
END;
GO
