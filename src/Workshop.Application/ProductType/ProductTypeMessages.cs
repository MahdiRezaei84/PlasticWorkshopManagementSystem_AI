namespace Workshop.Application
{
    public static class ProductTypeMessages
    {
        public const string CreateSucceeded = "ثبت نوع محصول با موفقیت انجام شد.";
        public const string CreateFormHasErrors = "ثبت نوع محصول انجام نشد: خطاهای فرم را برطرف کنید.";

        public const string EditSucceeded = "ویرایش نوع محصول با موفقیت انجام شد.";
        public const string EditFormHasErrors = "ویرایش نوع محصول انجام نشد: خطاهای فرم را برطرف کنید.";
        public const string EditNotFound = "ویرایش نوع محصول انجام نشد: این نوع محصول پیدا نشد.";

        public const string DeactivateSucceeded = "نوع محصول غیرفعال شد.";
        public const string DeactivateNotFound = "غیرفعال کردن نوع محصول انجام نشد: این نوع محصول پیدا نشد.";

        public const string ActivateSucceeded = "نوع محصول فعال شد.";
        public const string ActivateNotFound = "فعال کردن نوع محصول انجام نشد: این نوع محصول پیدا نشد.";

        public const string NameRequired = "نام نوع محصول را وارد کنید.";
        public const string NameTooLong = "نام نوع محصول حداکثر ۱۰۰ نویسه است.";
        public const string NameDuplicated = "نوع محصولی با این نام از قبل وجود دارد.";
    }
}
