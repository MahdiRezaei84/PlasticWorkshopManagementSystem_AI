using Workshop.Application.Contracts.Account;

namespace Workshop.Application.Tests.Account
{
    public class AccountApplicationTests
    {
        private readonly AccountApplication _application = new AccountApplication();

        [Fact]
        public void ValidateLogin_EmptyFields_FailsWithBothFieldErrors()
        {
            var result = _application.ValidateLogin(new LoginModel { UserName = " ", Password = "" });

            Assert.False(result.IsSucceeded);
            Assert.Equal(AccountMessages.FormIsIncomplete, result.Message);
            Assert.Equal(AccountMessages.UserNameRequired, result.FieldErrors[nameof(LoginModel.UserName)]);
            Assert.Equal(AccountMessages.PasswordRequired, result.FieldErrors[nameof(LoginModel.Password)]);
        }

        [Fact]
        public void ValidateLogin_FilledFields_Succeeds()
        {
            var result = _application.ValidateLogin(new LoginModel { UserName = "manager", Password = "secret-pass" });

            Assert.True(result.IsSucceeded);
            Assert.Empty(result.FieldErrors);
        }

        [Theory]
        [InlineData(true, false, true, AccountMessages.LoginSucceeded)]
        [InlineData(false, false, false, AccountMessages.WrongUserNameOrPassword)]
        [InlineData(false, true, false, AccountMessages.LockedOut)]
        public void GetLoginResult_GivesTheRightMessage(bool isSucceeded, bool isLockedOut, bool expectedSucceeded, string expectedMessage)
        {
            var result = _application.GetLoginResult(isSucceeded, isLockedOut);

            Assert.Equal(expectedSucceeded, result.IsSucceeded);
            Assert.Equal(expectedMessage, result.Message);
        }

        [Theory]
        [InlineData("/persons?edit=3", "/persons?edit=3")]
        [InlineData(null, "/")]
        [InlineData("", "/")]
        [InlineData("https://evil.example", "/")]
        [InlineData("//evil.example", "/")]
        [InlineData("/\\evil.example", "/")]
        public void GetSafeReturnUrl_AllowsOnlyLocalPages(string returnUrl, string expected)
        {
            Assert.Equal(expected, _application.GetSafeReturnUrl(returnUrl));
        }
    }
}
