-- Returns the user's saved JSON (no rows = this user has no history yet).
CREATE PROCEDURE TP_GetUserHistory
    @UserID INT
AS
BEGIN
    SELECT HistoryJson, LastUpdated
    FROM TP_UserHistory
    WHERE UserID = @UserID;
END;
GO
