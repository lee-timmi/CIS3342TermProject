-- One restaurant's menu, kept in its sections in the order they were added.
CREATE PROCEDURE TP_GetMenuItems
    @RestaurantID INT
AS
BEGIN
    SELECT m.MenuItemID, m.RestaurantID, m.Section, m.ItemName, m.Description, m.Price
    FROM TP_MenuItems m
    WHERE m.RestaurantID = @RestaurantID
    ORDER BY (SELECT MIN(s.MenuItemID) FROM TP_MenuItems s
              WHERE s.RestaurantID = m.RestaurantID AND s.Section = m.Section),
             m.MenuItemID;
END;
GO
