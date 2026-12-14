namespace Workshop.Application
{
    public static class ActivityTypeMessages
    {
        public const string CreateSucceeded = "ثبت نوع فعالیت با موفقیت انجام شد.";
        public const string CreateFormHasErrors = "ثبت نوع فعالیت انجام نشد: خطاهای فرم را برطرف کنید.";

        public const string EditSucceeded = "ویرایش نوع فعالیت با موفقیت انجام شد.";
        public const string EditFormHasErrors = "ویرایش نوع فعالیت انجام نشد: خطاهای فرم را برطرف کنید.";
        public const string EditNotFound = "ویرایش نوع فعالیت انجام نشد: این نوع فعالیت پیدا نشد.";

        public const string DeactivateSucceeded = "نوع فعالیت غیرفعال شد.";
        public const string DeactivateNotFound = "غیرفعال کردن نوع فعالیت انجام نشد: این نوع فعالیت پیدا نشد.";
        public const string DeactivateSystemItem = "غیرفعال کردن نوع فعالیت انجام نشد: این مورد سیستمی است.";

        public const string ActivateSucceeded = "نوع فعالیت فعال شد.";
        public const string ActivateNotFound = "فعال کردن نوع فعالیت انجام نشد: این نوع فعالیت پیدا نشد.";

        public const string NameRequired = "نام نوع فعالیت را وارد کنید.";
        public const string NameTooLong = "نام نوع فعالیت حداکثر ۱۰۰ نویسه است.";
        public const string NameDuplicated = "نوع فعالیتی با این نام از قبل وجود دارد.";
        public const string RateMustBePositive = "نرخ پیش‌فرض باید بیشتر از صفر باشد. برای کار بدون نرخ، آن را خالی بگذارید.";
    }
}
