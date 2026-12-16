using System.Globalization;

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
        public const string DeleteBelongsToLoad = "حذف فعالیت کارگر انجام نشد: این دستمزدِ یک بار ورودی است؛ آن را از خود بار حذف کنید.";
        public const string DeleteBelongsToSale = "حذف فعالیت کارگر انجام نشد: این دستمزدِ یک فروش است؛ آن را از خود فروش حذف کنید.";
        public const string DeleteUnexpectedError = "حذف فعالیت کارگر انجام نشد. دوباره تلاش کنید.";

        public const string RestoreSucceeded = "فعالیت کارگر برگردانده شد.";
        public const string RestoreNotFound = "برگرداندن فعالیت کارگر انجام نشد: این فعالیت پیدا نشد.";
        public const string RestoreBelongsToLoad = "برگرداندن فعالیت کارگر انجام نشد: این دستمزدِ یک بار ورودی است؛ خود بار را برگردانید.";
        public const string RestoreBelongsToSale = "برگرداندن فعالیت کارگر انجام نشد: این دستمزدِ یک فروش است؛ خود فروش را برگردانید.";
        public const string RestoreUnexpectedError = "برگرداندن فعالیت کارگر انجام نشد. دوباره تلاش کنید.";

        public const string FinalizeNoActivitySelected = "نهایی‌کردن فعالیت‌ها انجام نشد: هیچ فعالیتی انتخاب نشده است.";
        public const string FinalizeFormHasErrors = "نهایی‌کردن فعالیت‌ها انجام نشد: خطاهای فرم را برطرف کنید.";
        public const string FinalizeUnexpectedError = "نهایی‌کردن فعالیت‌ها انجام نشد. دوباره تلاش کنید.";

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
        public const string RateRequired = "نرخ هر کیلو را وارد کنید.";
        public const string NoActivitySelected = "دست‌کم یک فعالیت را انتخاب کنید.";
        public const string ActivityNotFound = "این فعالیت پیدا نشد.";
        public const string ActivityOfAnotherType = "این فعالیت از نوع انتخاب‌شده نیست.";
        public const string ActivityOfAnotherWorker = "این فعالیت مال کارگر انتخاب‌شده نیست.";
        public const string ActivityAlreadyFinalized = "این فعالیت قبلاً نهایی شده است.";
        public const string WeightRequired = "وزن این فعالیت را وارد کنید.";
        public const string FinalizeWeightMustBePositive = "وزن باید بیشتر از صفر باشد.";
        public const string WeightComesFromLoad = "وزن این دستمزد همان وزن خالص بار ورودی است؛ آن را در خود بار وارد کنید.";
        public const string WeightComesFromSale = "وزن این دستمزد همان وزن خالص فروش است؛ آن را در خود فروش وارد کنید.";

        // The only message with a number in it (e.g. "5 activities finalized successfully"), so it is a method.
        public static string FinalizeSucceeded(int count)
        {
            return count.ToString(CultureInfo.InvariantCulture) + " فعالیت با موفقیت نهایی شد.";
        }
    }
}
