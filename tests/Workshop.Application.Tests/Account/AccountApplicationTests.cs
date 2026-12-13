using _0_Framework.Infrastructure;
using Workshop.Application.Contracts.Account;
using Workshop.Domain.UserAgg;

namespace Workshop.Application.Tests.Account
{
    public class AccountApplicationTests
    {
        private readonly FakeUserRepository _userRepository;
        private readonly AccountApplication _application;

        public AccountApplicationTests()
        {
            _userRepository = new FakeUserRepository();
            _application = new AccountApplication(_userRepository);
        }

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

        [Fact]
        public void IsSignUpOpen_OnlyWhileThereIsNoUser()
        {
            Assert.True(_application.IsSignUpOpen());

            _userRepository.Users.Add(new FakeUser { UserName = "manager" });

            Assert.False(_application.IsSignUpOpen());
        }

        [Fact]
        public void SignUp_FirstUser_CreatesManagerWithNormalizedName()
        {
            var result = _application.SignUp(ValidSignUp());

            Assert.True(result.IsSucceeded);
            Assert.Equal(AccountMessages.SignUpSucceeded, result.Message);
            var user = Assert.Single(_userRepository.Users);
            Assert.Equal("علی کاظمی", user.FullName);
            Assert.Equal("manager", user.UserName);
            Assert.Equal("manager-pass", user.Password);
            Assert.Equal(Roles.ManagerId, user.RoleId);
            Assert.Equal(1, _userRepository.SaveCount);
        }

        [Fact]
        public void SignUp_WhenAUserExists_FailsAndCreatesNothing()
        {
            _userRepository.Users.Add(new FakeUser { UserName = "manager" });

            var result = _application.SignUp(ValidSignUp());

            Assert.False(result.IsSucceeded);
            Assert.Equal(AccountMessages.SignUpClosed, result.Message);
            Assert.Single(_userRepository.Users);
            Assert.Equal(0, _userRepository.SaveCount);
        }

        [Fact]
        public void SignUp_EmptyForm_FailsWithAllFieldErrors()
        {
            var result = _application.SignUp(new SignUpModel { FullName = " ", UserName = "", Password = "", ConfirmPassword = "" });

            Assert.False(result.IsSucceeded);
            Assert.Equal(AccountMessages.SignUpFormHasErrors, result.Message);
            Assert.Equal(AccountMessages.FullNameRequired, result.FieldErrors[nameof(SignUpModel.FullName)]);
            Assert.Equal(AccountMessages.UserNameRequired, result.FieldErrors[nameof(SignUpModel.UserName)]);
            Assert.Equal(AccountMessages.PasswordRequired, result.FieldErrors[nameof(SignUpModel.Password)]);
            Assert.Equal(AccountMessages.ConfirmPasswordRequired, result.FieldErrors[nameof(SignUpModel.ConfirmPassword)]);
            Assert.Empty(_userRepository.Users);
        }

        [Fact]
        public void SignUp_ShortPassword_Fails()
        {
            var command = ValidSignUp();
            command.Password = "short";
            command.ConfirmPassword = "short";

            var result = _application.SignUp(command);

            Assert.False(result.IsSucceeded);
            Assert.Equal(AccountMessages.PasswordTooShort, result.FieldErrors[nameof(SignUpModel.Password)]);
        }

        [Fact]
        public void SignUp_PasswordsDoNotMatch_Fails()
        {
            var command = ValidSignUp();
            command.ConfirmPassword = "another-pass";

            var result = _application.SignUp(command);

            Assert.False(result.IsSucceeded);
            Assert.Equal(AccountMessages.PasswordsDoNotMatch, result.FieldErrors[nameof(SignUpModel.ConfirmPassword)]);
        }

        [Theory]
        [InlineData("my manager")]
        [InlineData(" manager")]
        public void SignUp_UserNameWithSpace_Fails(string userName)
        {
            var command = ValidSignUp();
            command.UserName = userName;

            var result = _application.SignUp(command);

            Assert.False(result.IsSucceeded);
            Assert.Equal(AccountMessages.UserNameHasSpace, result.FieldErrors[nameof(SignUpModel.UserName)]);
        }

        [Fact]
        public void SignUp_FullNameTooLong_Fails()
        {
            var command = ValidSignUp();
            command.FullName = new string('ا', 101);

            var result = _application.SignUp(command);

            Assert.False(result.IsSucceeded);
            Assert.Equal(AccountMessages.FullNameTooLong, result.FieldErrors[nameof(SignUpModel.FullName)]);
        }

        private static SignUpModel ValidSignUp()
        {
            // Arabic ي in the name, to check that it is saved with Persian ی.
            return new SignUpModel { FullName = " علي کاظمی ", UserName = "manager", Password = "manager-pass", ConfirmPassword = "manager-pass" };
        }

        private sealed class FakeUser
        {
            public string FullName { get; set; }
            public string UserName { get; set; }
            public string Password { get; set; }
            public long RoleId { get; set; }
        }

        private sealed class FakeUserRepository : IUserRepository
        {
            public List<FakeUser> Users { get; } = new List<FakeUser>();
            public int SaveCount { get; private set; }

            public bool HasAnyUser()
            {
                return Users.Count > 0;
            }

            public void Create(string fullName, string userName, string password, long roleId)
            {
                Users.Add(new FakeUser { FullName = fullName, UserName = userName, Password = password, RoleId = roleId });
            }

            public void SaveChanges()
            {
                SaveCount++;
            }
        }
    }
}
