-- Adds a new account and its 3 security questions together (all or nothing). Returns the new UserID, or 0 if it failed.
CREATE PROCEDURE TP_AddUser
    @Username  VARCHAR(50),
    @Password  VARCHAR(256),
    @FirstName VARCHAR(50),
    @LastName  VARCHAR(50),
    @Email     VARCHAR(100),
    @Phone     VARCHAR(20),
    @UserType  VARCHAR(20),
    @VerificationCode VARCHAR(10),
    @Question1 VARCHAR(200), @Answer1 VARCHAR(256),
    @Question2 VARCHAR(200), @Answer2 VARCHAR(256),
    @Question3 VARCHAR(200), @Answer3 VARCHAR(256)
AS
BEGIN
    BEGIN TRY
        BEGIN TRANSACTION;

        INSERT INTO TP_UserTable (Username, Password, FirstName, LastName, Email, Phone, UserType, VerificationCode)
        VALUES (@Username, @Password, @FirstName, @LastName, @Email, @Phone, @UserType, @VerificationCode);

        DECLARE @NewUserID INT = SCOPE_IDENTITY();

        INSERT INTO TP_SecurityQuestions (UserID, QuestionText, Answer)
        VALUES (@NewUserID, @Question1, @Answer1),
               (@NewUserID, @Question2, @Answer2),
               (@NewUserID, @Question3, @Answer3);

        COMMIT TRANSACTION;
        SELECT @NewUserID AS NewUserID;
    END TRY
    BEGIN CATCH
        ROLLBACK TRANSACTION;
        SELECT 0 AS NewUserID;
    END CATCH
END;
GO
