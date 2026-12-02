create procedure TP_GetAllAnswers
as
begin
	select QuestionID, Answer from TP_SecurityQuestions;
end;
GO
