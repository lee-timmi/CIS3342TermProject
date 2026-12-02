-- Saves one security answer (encrypted).
create procedure TP_UpdateAnswer
	@QuestionID int,
	@Answer varchar(256)
as
begin
	update TP_SecurityQuestions set Answer = @Answer where QuestionID = @QuestionID;
end;
GO
