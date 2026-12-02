-- Finds the account that uses an email (for "forgot username").
CREATE PROCEDURE TP_GetUserByEmail
    @Email VARCHAR(100)
AS
BEGIN
    SELECT TOP 1 UserID, Username
    FROM TP_UserTable
    WHERE Email = @Email
    ORDER BY UserID;
END;
GO
