-- Saves a user's new password (encrypted).
create procedure TP_UpdatePassword
	@UserID int,
	@Password Varchar(256)
as
begin
	update TP_UserTable set Password = @Password where UserID = @UserID;
end;
GO
