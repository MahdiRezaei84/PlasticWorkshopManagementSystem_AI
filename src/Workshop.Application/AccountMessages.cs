namespace Workshop.Application
{
    public static class AccountMessages
    {
        public const string LoginSucceeded = "ورود با موفقیت انجام شد.";
        public const string WrongUserNameOrPassword = "نام کاربری یا رمز عبور درست نیست.";
        public const string LockedOut = "ورود انجام نشد: به‌خاطر چند تلاش ناموفق، حساب چند دقیقه قفل شده است. کمی بعد دوباره تلاش کنید.";
        public const string FormIsIncomplete = "ورود انجام نشد: نام کاربری و رمز عبور را وارد کنید.";
        public const string UserNameRequired = "نام کاربری را وارد کنید.";
        public const string PasswordRequired = "رمز عبور را وارد کنید.";

        public const string SignUpSucceeded = "ثبت‌نام با موفقیت انجام شد.";
        public const string SignUpFormHasErrors = "ثبت‌نام انجام نشد: خطاهای فرم را برطرف کنید.";
        public const string SignUpClosed = "ثبت‌نام انجام نشد: حساب مدیر قبلاً ساخته شده است. با حساب خود وارد شوید.";
        public const string FullNameRequired = "نام و نام خانوادگی را وارد کنید.";
        public const string FullNameTooLong = "نام و نام خانوادگی حداکثر ۱۰۰ نویسه است.";
        public const string UserNameHasSpace = "نام کاربری نباید فاصله داشته باشد.";
        public const string PasswordTooShort = "رمز عبور باید دست‌کم ۸ نویسه باشد.";
        public const string ConfirmPasswordRequired = "تکرار رمز عبور را وارد کنید.";
        public const string PasswordsDoNotMatch = "تکرار رمز عبور با رمز عبور یکی نیست.";
    }
}
