create procedure TP_GetAllPasswords
as
begin
	select UserID, Password from TP_UserTable;
end;
GO
