namespace Workshop.Application
{
    public static class ExpenseTypeMessages
    {
        public const string CreateSucceeded = "ثبت نوع هزینه با موفقیت انجام شد.";
        public const string CreateFormHasErrors = "ثبت نوع هزینه انجام نشد: خطاهای فرم را برطرف کنید.";

        public const string EditSucceeded = "ویرایش نوع هزینه با موفقیت انجام شد.";
        public const string EditFormHasErrors = "ویرایش نوع هزینه انجام نشد: خطاهای فرم را برطرف کنید.";
        public const string EditNotFound = "ویرایش نوع هزینه انجام نشد: این نوع هزینه پیدا نشد.";

        public const string DeactivateSucceeded = "نوع هزینه غیرفعال شد.";
        public const string DeactivateNotFound = "غیرفعال کردن نوع هزینه انجام نشد: این نوع هزینه پیدا نشد.";

        public const string ActivateSucceeded = "نوع هزینه فعال شد.";
        public const string ActivateNotFound = "فعال کردن نوع هزینه انجام نشد: این نوع هزینه پیدا نشد.";

        public const string NameRequired = "نام نوع هزینه را وارد کنید.";
        public const string NameTooLong = "نام نوع هزینه حداکثر ۱۰۰ نویسه است.";
        public const string NameDuplicated = "نوع هزینه‌ای با این نام از قبل وجود دارد.";
    }
}
