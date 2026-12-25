/*
  Run only after:
  1) Starting the API once (the Admin role is seeded).
  2) Registering the intended administrator through /api/auth/register.
  3) Replacing the email below with that exact account email.

  Execute as a trusted database administrator. Never expose this script as an API.
*/
SET XACT_ABORT ON;
BEGIN TRANSACTION;

DECLARE @Email nvarchar(256) = N'admin@example.com';
DECLARE @UserId nvarchar(450);
DECLARE @RoleId nvarchar(450);

SELECT @UserId = [Id] FROM [dbo].[AspNetUsers] WHERE [NormalizedEmail] = UPPER(@Email);
SELECT @RoleId = [Id] FROM [dbo].[AspNetRoles] WHERE [NormalizedName] = N'ADMIN';

IF @UserId IS NULL
    THROW 50001, 'Admin user not found. Register the account first.', 1;
IF @RoleId IS NULL
    THROW 50002, 'Admin role not found. Start the API to seed roles first.', 1;

IF NOT EXISTS (SELECT 1 FROM [dbo].[AspNetUserRoles] WHERE [UserId] = @UserId AND [RoleId] = @RoleId)
    INSERT INTO [dbo].[AspNetUserRoles] ([UserId], [RoleId]) VALUES (@UserId, @RoleId);

COMMIT TRANSACTION;
