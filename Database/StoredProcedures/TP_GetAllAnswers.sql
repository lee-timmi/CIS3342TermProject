-- Every security answer, for the one-time job that encrypted the answers carried over as plain text.
create procedure TP_GetAllAnswers
as
begin
	select QuestionID, Answer from TP_SecurityQuestions;
end;
GO
