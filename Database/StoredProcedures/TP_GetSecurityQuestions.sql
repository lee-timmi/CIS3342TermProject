-- One user's 3 security questions and their (encrypted) answers.
CREATE PROCEDURE TP_GetSecurityQuestions
    @UserID INT
AS
BEGIN
    SELECT QuestionID, QuestionText, Answer
    FROM TP_SecurityQuestions
    WHERE UserID = @UserID
    ORDER BY QuestionID;
END;
GO
