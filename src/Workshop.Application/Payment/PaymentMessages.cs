namespace Workshop.Application
{
    public static class PaymentMessages
    {
        public const string CreateSucceeded = "ثبت پرداخت با موفقیت انجام شد.";
        public const string CreateFormHasErrors = "ثبت پرداخت انجام نشد: خطاهای فرم را برطرف کنید.";
        public const string CreateUnexpectedError = "ثبت پرداخت انجام نشد. دوباره تلاش کنید.";

        public const string CreateWithDiscountSucceeded = "پرداخت و تخفیف با موفقیت ثبت شد.";
        public const string CreateWithDiscountFormHasErrors = "ثبت پرداخت و تخفیف انجام نشد: خطاهای فرم را برطرف کنید.";
        public const string CreateWithDiscountBalanceNotFinal = "ثبت پرداخت و تخفیف انجام نشد: مانده حساب این طرف حساب نهایی نیست؛ اول بارهای نهایی‌نشده را نهایی کنید.";
        public const string CreateWithDiscountNoRemainder = "ثبت پرداخت و تخفیف انجام نشد: مبلغ باید کمتر از مانده حساب در همین جهت باشد.";
        public const string CreateWithDiscountUnexpectedError = "ثبت پرداخت و تخفیف انجام نشد. دوباره تلاش کنید.";

        public const string EditSucceeded = "ویرایش پرداخت با موفقیت انجام شد.";
        public const string EditFormHasErrors = "ویرایش پرداخت انجام نشد: خطاهای فرم را برطرف کنید.";
        public const string EditNotFound = "ویرایش پرداخت انجام نشد: این پرداخت پیدا نشد.";
        public const string EditIsDirectTransfer = "ویرایش پرداخت انجام نشد: این ردیف بخشی از یک انتقال مستقیم است و باید از فرم انتقال مستقیم ویرایش شود.";
        public const string EditUnexpectedError = "ویرایش پرداخت انجام نشد. دوباره تلاش کنید.";

        public const string DeleteSucceeded = "پرداخت حذف شد.";
        public const string DeleteNotFound = "حذف پرداخت انجام نشد: این پرداخت پیدا نشد.";
        public const string DeleteUnexpectedError = "حذف پرداخت انجام نشد. دوباره تلاش کنید.";

        public const string RestoreSucceeded = "پرداخت برگردانده شد.";
        public const string RestoreNotFound = "برگرداندن پرداخت انجام نشد: این پرداخت پیدا نشد.";
        public const string RestoreUnexpectedError = "برگرداندن پرداخت انجام نشد. دوباره تلاش کنید.";

        public const string DateRequired = "تاریخ را وارد کنید.";
        public const string PersonRequired = "طرف حساب را انتخاب کنید.";
        public const string PersonNotAvailable = "این طرف حساب پیدا نشد یا غیرفعال است.";
        public const string DirectionRequired = "نوع (پرداخت یا دریافت) را انتخاب کنید.";
        public const string AmountRequired = "مبلغ را وارد کنید.";
        public const string AmountMustBePositive = "مبلغ باید بیشتر از صفر باشد.";
        public const string MethodRequired = "روش پرداخت را انتخاب کنید.";
        public const string ChequeOnlyForReceipts = "چک فقط برای دریافت ثبت می‌شود.";
        public const string DiscountNotAllowed = "تخفیف را نمی‌توان مستقیم انتخاب کرد.";
        public const string DiscountBalanceNotFinal = "مانده حساب نهایی نیست؛ تخفیف ثبت نمی‌شود.";
        public const string DiscountNoRemainder = "تخفیف فقط وقتی ثبت می‌شود که مبلغ کمتر از مانده حساب باشد.";
        public const string DescriptionTooLong = "توضیحات حداکثر ۵۰۰ نویسه است.";
    }
}
