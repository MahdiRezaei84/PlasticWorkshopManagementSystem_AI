using System.Globalization;

namespace Workshop.Application
{
    // The weight messages (gross, tare, net) are shared with the incoming load: see IncomingLoadValidator.ValidateWeights.
    public static class OutgoingLoadMessages
    {
        public const string CreateSucceeded = "ثبت فروش با موفقیت انجام شد.";
        public const string CreateFormHasErrors = "ثبت فروش انجام نشد: خطاهای فرم را برطرف کنید.";
        public const string CreateUnexpectedError = "ثبت فروش انجام نشد. دوباره تلاش کنید.";

        public const string EditSucceeded = "ویرایش فروش با موفقیت انجام شد.";
        public const string EditFormHasErrors = "ویرایش فروش انجام نشد: خطاهای فرم را برطرف کنید.";
        public const string EditNotFound = "ویرایش فروش انجام نشد: این فروش پیدا نشد.";
        public const string EditUnexpectedError = "ویرایش فروش انجام نشد. دوباره تلاش کنید.";

        public const string DeleteSucceeded = "فروش حذف شد.";
        public const string DeleteNotFound = "حذف فروش انجام نشد: این فروش پیدا نشد.";
        public const string DeleteUnexpectedError = "حذف فروش انجام نشد. دوباره تلاش کنید.";

        public const string RestoreSucceeded = "فروش برگردانده شد.";
        public const string RestoreNotFound = "برگرداندن فروش انجام نشد: این فروش پیدا نشد.";
        public const string RestoreUnexpectedError = "برگرداندن فروش انجام نشد. دوباره تلاش کنید.";

        public const string FinalizeNoSaleSelected = "نهایی‌کردن فروش‌ها انجام نشد: هیچ فروشی انتخاب نشده است.";
        public const string FinalizeFormHasErrors = "نهایی‌کردن فروش‌ها انجام نشد: خطاهای فرم را برطرف کنید.";
        public const string FinalizeUnexpectedError = "نهایی‌کردن فروش‌ها انجام نشد. دوباره تلاش کنید.";

        public const string DateRequired = "تاریخ را وارد کنید.";
        public const string BuyerRequired = "خریدار را انتخاب کنید.";
        public const string BuyerNotAvailable = "این خریدار پیدا نشد یا غیرفعال است.";
        public const string ProductTypeRequired = "نوع محصول را انتخاب کنید.";
        public const string ProductTypeNotAvailable = "این نوع محصول پیدا نشد یا غیرفعال است.";
        public const string LossKilogramsRequired = "مقدار افت را به کیلوگرم وارد کنید.";
        public const string LossKilogramsOutOfRange = "افت باید بین صفر و وزن خالص باشد.";
        public const string LossPercentRequired = "درصد افت را وارد کنید.";
        public const string LossPercentOutOfRange = "درصد افت باید بین ۰ و ۱۰۰ باشد.";
        public const string LossPercentTooManyDecimals = "درصد افت حداکثر دو رقم اعشار دارد.";
        public const string PriceMustNotBeNegative = "قیمت نمی‌تواند منفی باشد.";
        public const string TotalAmountRequired = "مبلغ کل را وارد کنید.";
        public const string TotalAmountMustNotBeNegative = "مبلغ کل نمی‌تواند منفی باشد.";
        public const string LossModeRequired = "نوع کسر افت را انتخاب کنید.";
        public const string PriceRequired = "قیمت هر کیلو را وارد کنید.";
        public const string NoSaleSelected = "دست‌کم یک فروش را انتخاب کنید.";
        public const string SaleNotFound = "این فروش پیدا نشد.";
        public const string SaleOfAnotherBuyer = "این فروش مال خریدار انتخاب‌شده نیست.";
        public const string SaleAlreadyFinalized = "این فروش قبلاً نهایی شده است.";
        public const string SaleNetWeightMissing = "وزن خالص این فروش وارد نشده است؛ آن را با ویرایش فروش نهایی کنید.";
        public const string DescriptionTooLong = "توضیحات حداکثر ۵۰۰ نویسه است.";

        // The only message with a number in it (e.g. "3 sales finalized successfully"), so it is a method.
        public static string FinalizeSucceeded(int count)
        {
            return count.ToString(CultureInfo.InvariantCulture) + " فروش با موفقیت نهایی شد.";
        }
    }
}
