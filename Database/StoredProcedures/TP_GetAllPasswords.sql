-- Every password, for the one-time job that encrypted the passwords carried over as plain text.
create procedure TP_GetAllPasswords
as
begin
	select UserID, Password from TP_UserTable;
end;
GO
