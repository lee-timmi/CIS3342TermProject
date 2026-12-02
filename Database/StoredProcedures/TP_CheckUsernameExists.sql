CREATE PROCEDURE TP_CheckUsernameExists
    @Username VARCHAR(50)
AS
BEGIN
    SELECT COUNT(*) AS UsernameCount
    FROM TP_UserTable
    WHERE Username = @Username;
END;
GO
