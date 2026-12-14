namespace Workshop.Application
{
    public static class WorkerActivityMessages
    {
        public const string CreateSucceeded = "ثبت فعالیت کارگر با موفقیت انجام شد.";
        public const string CreateFormHasErrors = "ثبت فعالیت کارگر انجام نشد: خطاهای فرم را برطرف کنید.";
        public const string CreateUnexpectedError = "ثبت فعالیت کارگر انجام نشد. دوباره تلاش کنید.";

        public const string EditSucceeded = "ویرایش فعالیت کارگر با موفقیت انجام شد.";
        public const string EditFormHasErrors = "ویرایش فعالیت کارگر انجام نشد: خطاهای فرم را برطرف کنید.";
        public const string EditNotFound = "ویرایش فعالیت کارگر انجام نشد: این فعالیت پیدا نشد.";
        public const string EditUnexpectedError = "ویرایش فعالیت کارگر انجام نشد. دوباره تلاش کنید.";

        public const string DeleteSucceeded = "فعالیت کارگر حذف شد.";
        public const string DeleteNotFound = "حذف فعالیت کارگر انجام نشد: این فعالیت پیدا نشد.";
        public const string DeleteUnexpectedError = "حذف فعالیت کارگر انجام نشد. دوباره تلاش کنید.";

        public const string RestoreSucceeded = "فعالیت کارگر برگردانده شد.";
        public const string RestoreNotFound = "برگرداندن فعالیت کارگر انجام نشد: این فعالیت پیدا نشد.";
        public const string RestoreUnexpectedError = "برگرداندن فعالیت کارگر انجام نشد. دوباره تلاش کنید.";

        public const string DateRequired = "تاریخ را وارد کنید.";
        public const string WorkerRequired = "کارگر را انتخاب کنید.";
        public const string WorkerNotAvailable = "این کارگر پیدا نشد یا غیرفعال است.";
        public const string ActivityTypeRequired = "نوع فعالیت را انتخاب کنید.";
        public const string ActivityTypeNotAvailable = "این نوع فعالیت پیدا نشد یا غیرفعال است.";
        public const string ProductTypeRequired = "برای این نوع فعالیت، نوع محصول را انتخاب کنید.";
        public const string ProductTypeNotAvailable = "این نوع محصول پیدا نشد یا غیرفعال است.";
        public const string WeightMustBePositive = "وزن باید بیشتر از صفر باشد. اگر هنوز معلوم نیست، آن را خالی بگذارید.";
        public const string RateMustBePositive = "نرخ باید بیشتر از صفر باشد. اگر هنوز معلوم نیست، آن را خالی بگذارید.";
        public const string AmountRequired = "مبلغ را وارد کنید.";
        public const string AmountMustBePositive = "مبلغ باید بیشتر از صفر باشد.";
        public const string DescriptionTooLong = "توضیحات حداکثر ۵۰۰ نویسه است.";
    }
}
