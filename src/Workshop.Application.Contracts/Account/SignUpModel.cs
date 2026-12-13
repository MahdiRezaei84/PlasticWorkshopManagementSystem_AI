namespace Workshop.Application.Contracts.Account
{
    // What the sign-up form sends. Only the first user of the system signs up; that user becomes the Manager.
    public class SignUpModel
    {
        public string FullName { get; set; }
        public string UserName { get; set; }
        public string Password { get; set; }
        public string ConfirmPassword { get; set; }
    }
}
