using System.Globalization;

namespace Workshop.Application
{
    public static class IncomingLoadMessages
    {
        public const string CreateSucceeded = "ثبت بار ورودی با موفقیت انجام شد.";
        public const string CreateFormHasErrors = "ثبت بار ورودی انجام نشد: خطاهای فرم را برطرف کنید.";
        public const string CreateUnexpectedError = "ثبت بار ورودی انجام نشد. دوباره تلاش کنید.";

        public const string EditSucceeded = "ویرایش بار ورودی با موفقیت انجام شد.";
        public const string EditFormHasErrors = "ویرایش بار ورودی انجام نشد: خطاهای فرم را برطرف کنید.";
        public const string EditNotFound = "ویرایش بار ورودی انجام نشد: این بار پیدا نشد.";
        public const string EditUnexpectedError = "ویرایش بار ورودی انجام نشد. دوباره تلاش کنید.";

        public const string DeleteSucceeded = "بار ورودی حذف شد.";
        public const string DeleteNotFound = "حذف بار ورودی انجام نشد: این بار پیدا نشد.";
        public const string DeleteUnexpectedError = "حذف بار ورودی انجام نشد. دوباره تلاش کنید.";

        public const string RestoreSucceeded = "بار ورودی برگردانده شد.";
        public const string RestoreNotFound = "برگرداندن بار ورودی انجام نشد: این بار پیدا نشد.";
        public const string RestoreUnexpectedError = "برگرداندن بار ورودی انجام نشد. دوباره تلاش کنید.";

        public const string FinalizeNoLoadSelected = "نهایی‌کردن بارها انجام نشد: هیچ باری انتخاب نشده است.";
        public const string FinalizeFormHasErrors = "نهایی‌کردن بارها انجام نشد: خطاهای فرم را برطرف کنید.";
        public const string FinalizeUnexpectedError = "نهایی‌کردن بارها انجام نشد. دوباره تلاش کنید.";

        public const string DateRequired = "تاریخ را وارد کنید.";
        public const string SupplierRequired = "تأمین‌کننده را انتخاب کنید.";
        public const string SupplierNotAvailable = "این تأمین‌کننده پیدا نشد یا غیرفعال است.";
        public const string GrossWeightRequired = "وزن پر را هم وارد کنید، یا وزن خالی را پاک کنید.";
        public const string TareWeightRequired = "وزن خالی را هم وارد کنید، یا وزن پر را پاک کنید.";
        public const string GrossWeightMustBePositive = "وزن پر باید بیشتر از صفر باشد.";
        public const string TareWeightMustBePositive = "وزن خالی باید بیشتر از صفر باشد.";
        public const string TareMustBeLessThanGross = "وزن خالی باید کمتر از وزن پر باشد.";
        public const string NetWeightMustBePositive = "وزن خالص باید بیشتر از صفر باشد.";
        public const string WasteKilogramsRequired = "مقدار ضایعات را به کیلوگرم وارد کنید.";
        public const string WasteKilogramsOutOfRange = "ضایعات باید بین صفر و وزن خالص باشد.";
        public const string WastePercentRequired = "درصد ضایعات را وارد کنید.";
        public const string WastePercentOutOfRange = "درصد ضایعات باید بین ۰ و ۱۰۰ باشد.";
        public const string WastePercentTooManyDecimals = "درصد ضایعات حداکثر دو رقم اعشار دارد.";
        public const string PriceMustNotBeNegative = "قیمت نمی‌تواند منفی باشد.";
        public const string TotalAmountRequired = "مبلغ کل را وارد کنید.";
        public const string TotalAmountMustNotBeNegative = "مبلغ کل نمی‌تواند منفی باشد.";
        public const string WasteModeRequired = "نوع کسر ضایعات را انتخاب کنید.";
        public const string PriceRequired = "قیمت هر کیلو را وارد کنید.";
        public const string NoLoadSelected = "دست‌کم یک بار را انتخاب کنید.";
        public const string LoadNotFound = "این بار پیدا نشد.";
        public const string LoadOfAnotherSupplier = "این بار مال تأمین‌کننده انتخاب‌شده نیست.";
        public const string LoadAlreadyFinalized = "این بار قبلاً نهایی شده است.";
        public const string LoadNetWeightMissing = "وزن خالص این بار وارد نشده است؛ آن را با ویرایش بار نهایی کنید.";
        public const string DescriptionTooLong = "توضیحات حداکثر ۵۰۰ نویسه است.";

        // The only message with a number in it (e.g. "3 loads finalized successfully"), so it is a method.
        public static string FinalizeSucceeded(int count)
        {
            return count.ToString(CultureInfo.InvariantCulture) + " بار با موفقیت نهایی شد.";
        }
    }
}
