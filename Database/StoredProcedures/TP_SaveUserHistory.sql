-- Saves the user's JSON: updates their row if they have one, otherwise adds it.
CREATE PROCEDURE TP_SaveUserHistory
    @UserID INT,
    @HistoryJson VARCHAR(MAX)
AS
BEGIN
    IF EXISTS (SELECT 1 FROM TP_UserHistory WHERE UserID = @UserID)
        UPDATE TP_UserHistory
        SET HistoryJson = @HistoryJson, LastUpdated = GETDATE()
        WHERE UserID = @UserID;
    ELSE
        INSERT INTO TP_UserHistory (UserID, HistoryJson)
        VALUES (@UserID, @HistoryJson);
END;
GO
