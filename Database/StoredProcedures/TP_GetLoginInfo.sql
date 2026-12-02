CREATE PROCEDURE TP_GetLoginInfo
    @Username VARCHAR(50)
AS
BEGIN
    SELECT UserID, Password, FirstName, UserType, IsVerified
    FROM TP_UserTable
    WHERE Username = @Username;
END;
GO
