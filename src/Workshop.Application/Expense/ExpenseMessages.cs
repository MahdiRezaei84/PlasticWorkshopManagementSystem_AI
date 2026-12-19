namespace Workshop.Application
{
    public static class ExpenseMessages
    {
        public const string CreateSucceeded = "ثبت هزینه با موفقیت انجام شد.";
        public const string CreateFormHasErrors = "ثبت هزینه انجام نشد: خطاهای فرم را برطرف کنید.";
        public const string CreateUnexpectedError = "ثبت هزینه انجام نشد. دوباره تلاش کنید.";

        public const string EditSucceeded = "ویرایش هزینه با موفقیت انجام شد.";
        public const string EditFormHasErrors = "ویرایش هزینه انجام نشد: خطاهای فرم را برطرف کنید.";
        public const string EditNotFound = "ویرایش هزینه انجام نشد: این هزینه پیدا نشد.";
        public const string EditUnexpectedError = "ویرایش هزینه انجام نشد. دوباره تلاش کنید.";

        public const string DeleteSucceeded = "هزینه حذف شد.";
        public const string DeleteNotFound = "حذف هزینه انجام نشد: این هزینه پیدا نشد.";
        public const string DeleteUnexpectedError = "حذف هزینه انجام نشد. دوباره تلاش کنید.";

        public const string RestoreSucceeded = "هزینه برگردانده شد.";
        public const string RestoreNotFound = "برگرداندن هزینه انجام نشد: این هزینه پیدا نشد.";
        public const string RestoreUnexpectedError = "برگرداندن هزینه انجام نشد. دوباره تلاش کنید.";

        public const string DateRequired = "تاریخ را وارد کنید.";
        public const string ExpenseTypeRequired = "نوع هزینه را انتخاب کنید.";
        public const string ExpenseTypeNotAvailable = "این نوع هزینه پیدا نشد یا غیرفعال است.";
        public const string AmountRequired = "مبلغ را وارد کنید.";
        public const string AmountMustBePositive = "مبلغ باید بیشتر از صفر باشد.";
        public const string DescriptionTooLong = "توضیحات حداکثر ۵۰۰ نویسه است.";
    }
}
