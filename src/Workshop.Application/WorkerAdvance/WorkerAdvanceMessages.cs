namespace Workshop.Application
{
    public static class WorkerAdvanceMessages
    {
        public const string CreateSucceeded = "ثبت مساعده با موفقیت انجام شد.";
        public const string CreateFormHasErrors = "ثبت مساعده انجام نشد: خطاهای فرم را برطرف کنید.";
        public const string CreateUnexpectedError = "ثبت مساعده انجام نشد. دوباره تلاش کنید.";

        public const string EditSucceeded = "ویرایش مساعده با موفقیت انجام شد.";
        public const string EditFormHasErrors = "ویرایش مساعده انجام نشد: خطاهای فرم را برطرف کنید.";
        public const string EditNotFound = "ویرایش مساعده انجام نشد: این مساعده پیدا نشد.";
        public const string EditUnexpectedError = "ویرایش مساعده انجام نشد. دوباره تلاش کنید.";

        public const string DeleteSucceeded = "مساعده حذف شد.";
        public const string DeleteNotFound = "حذف مساعده انجام نشد: این مساعده پیدا نشد.";
        public const string DeleteUnexpectedError = "حذف مساعده انجام نشد. دوباره تلاش کنید.";

        public const string RestoreSucceeded = "مساعده برگردانده شد.";
        public const string RestoreNotFound = "برگرداندن مساعده انجام نشد: این مساعده پیدا نشد.";
        public const string RestoreUnexpectedError = "برگرداندن مساعده انجام نشد. دوباره تلاش کنید.";

        public const string DateRequired = "تاریخ را وارد کنید.";
        public const string WorkerRequired = "کارگر را انتخاب کنید.";
        public const string WorkerNotAvailable = "این کارگر پیدا نشد یا غیرفعال است.";
        public const string AdvanceTypeRequired = "نوع مساعده را انتخاب کنید.";
        public const string AdvanceTypeNotAvailable = "این نوع مساعده پیدا نشد یا غیرفعال است.";
        public const string AmountRequired = "مبلغ را وارد کنید.";
        public const string AmountMustBePositive = "مبلغ باید بیشتر از صفر باشد.";
        public const string DescriptionTooLong = "توضیحات حداکثر ۵۰۰ نویسه است.";
    }
}
