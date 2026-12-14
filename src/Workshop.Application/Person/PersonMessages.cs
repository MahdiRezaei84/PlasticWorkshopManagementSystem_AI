namespace Workshop.Application
{
    public static class PersonMessages
    {
        public const string CreateSucceeded = "ثبت شخص با موفقیت انجام شد.";
        public const string CreateFormHasErrors = "ثبت شخص انجام نشد: خطاهای فرم را برطرف کنید.";
        public const string CreateNoRole = "ثبت شخص انجام نشد: حداقل یک نقش را انتخاب کنید.";

        public const string EditSucceeded = "ویرایش شخص با موفقیت انجام شد.";
        public const string EditFormHasErrors = "ویرایش شخص انجام نشد: خطاهای فرم را برطرف کنید.";
        public const string EditNoRole = "ویرایش شخص انجام نشد: حداقل یک نقش را انتخاب کنید.";
        public const string EditNotFound = "ویرایش شخص انجام نشد: این شخص پیدا نشد.";

        public const string DeactivateSucceeded = "شخص غیرفعال شد.";
        public const string DeactivateNotFound = "غیرفعال کردن شخص انجام نشد: این شخص پیدا نشد.";

        public const string ActivateSucceeded = "شخص فعال شد.";
        public const string ActivateNotFound = "فعال کردن شخص انجام نشد: این شخص پیدا نشد.";

        public const string FullNameRequired = "نام و نام خانوادگی را وارد کنید.";
        public const string FullNameTooLong = "نام و نام خانوادگی حداکثر ۱۰۰ نویسه است.";
        public const string RoleRequired = "حداقل یک نقش را انتخاب کنید.";
        public const string PhoneInvalid = "شماره تلفن فقط با رقم و بین ۸ تا ۱۱ رقم است.";
        public const string DescriptionTooLong = "توضیحات حداکثر ۵۰۰ نویسه است.";
        public const string OpeningBalanceNegative = "مبلغ مانده اول دوره نمی‌تواند منفی باشد.";
    }
}
