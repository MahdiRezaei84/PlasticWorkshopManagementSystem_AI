namespace Workshop.Application
{
    public static class AdvanceTypeMessages
    {
        public const string CreateSucceeded = "ثبت نوع مساعده با موفقیت انجام شد.";
        public const string CreateFormHasErrors = "ثبت نوع مساعده انجام نشد: خطاهای فرم را برطرف کنید.";

        public const string EditSucceeded = "ویرایش نوع مساعده با موفقیت انجام شد.";
        public const string EditFormHasErrors = "ویرایش نوع مساعده انجام نشد: خطاهای فرم را برطرف کنید.";
        public const string EditNotFound = "ویرایش نوع مساعده انجام نشد: این نوع مساعده پیدا نشد.";

        public const string DeactivateSucceeded = "نوع مساعده غیرفعال شد.";
        public const string DeactivateNotFound = "غیرفعال کردن نوع مساعده انجام نشد: این نوع مساعده پیدا نشد.";

        public const string ActivateSucceeded = "نوع مساعده فعال شد.";
        public const string ActivateNotFound = "فعال کردن نوع مساعده انجام نشد: این نوع مساعده پیدا نشد.";

        public const string NameRequired = "نام نوع مساعده را وارد کنید.";
        public const string NameTooLong = "نام نوع مساعده حداکثر ۱۰۰ نویسه است.";
        public const string NameDuplicated = "نوع مساعده‌ای با این نام از قبل وجود دارد.";
    }
}
