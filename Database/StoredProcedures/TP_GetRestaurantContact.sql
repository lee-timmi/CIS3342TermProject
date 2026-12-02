-- The restaurant's name + its rep's first name and email (NULL rep columns if it has no rep).
CREATE PROCEDURE TP_GetRestaurantContact
    @RestaurantID INT
AS
BEGIN
    SELECT r.RestaurantID, r.RestaurantName, r.RestaurantCity, r.RestaurantState,
           u.FirstName AS RepFirstName, u.Email AS RepEmail
    FROM TP_Restaurants r
    LEFT JOIN TP_UserTable u ON u.UserID = r.RepresentativeUserID
    WHERE r.RestaurantID = @RestaurantID;
END;
GO
