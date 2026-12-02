-- Saves a new reservation as Pending. Returns the new ReservationID (SELECT, so ExecuteScalarFunction can read it).
-- @UserID is NULL for a visitor without an account. CreatedDate fills itself in (GETDATE() default).
CREATE PROCEDURE TP_AddReservation
    @RestaurantID INT,
    @UserID INT,
    @ContactName VARCHAR(100),
    @ContactPhone VARCHAR(20),
    @ContactEmail VARCHAR(100),
    @ReservationDateTime DATETIME,
    @PartySize INT,
    @SpecialRequests VARCHAR(500)
AS
BEGIN
    INSERT INTO TP_Reservations (RestaurantID, UserID, ContactName, ContactPhone, ContactEmail,
        ReservationDateTime, PartySize, SpecialRequests, Status)
    VALUES (@RestaurantID, @UserID, @ContactName, @ContactPhone, @ContactEmail,
        @ReservationDateTime, @PartySize, @SpecialRequests, 'Pending');

    SELECT CAST(SCOPE_IDENTITY() AS INT) AS NewReservationID;
END;
GO
