-- Marks the account verified if the code matches (two-step verification). Clears the code so it can't be used again.
CREATE PROCEDURE TP_VerifyAccount
    @Username VARCHAR(50),
    @Code     VARCHAR(10)
AS
BEGIN
    UPDATE TP_UserTable
    SET IsVerified = 1,
        VerificationCode = NULL
    WHERE Username = @Username
      AND VerificationCode = @Code
      AND IsVerified = 0;
END;
GO
