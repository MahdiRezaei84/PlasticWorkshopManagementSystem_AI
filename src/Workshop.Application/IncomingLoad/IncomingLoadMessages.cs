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

        public const string DateRequired = "تاریخ را وارد کنید.";
        public const string SupplierRequired = "تأمین‌کننده را انتخاب کنید.";
        public const string SupplierNotAvailable = "این تأمین‌کننده پیدا نشد یا غیرفعال است.";
        public const string GrossWeightRequired = "وزن پر را هم وارد کنید، یا وزن خالی را پاک کنید.";
        public const string TareWeightRequired = "وزن خالی را هم وارد کنید، یا وزن پر را پاک کنید.";
        public const string GrossWeightMustBePositive = "وزن پر باید بیشتر از صفر باشد.";
        public const string TareWeightMustBePositive = "وزن خالی باید بیشتر از صفر باشد.";
        public const string TareMustBeLessThanGross = "وزن خالی باید کمتر از وزن پر باشد.";
        public const string NetWeightRequired = "وزن خالص را وارد کنید.";
        public const string NetWeightMustBePositive = "وزن خالص باید بیشتر از صفر باشد.";
        public const string WasteKilogramsRequired = "مقدار ضایعات را به کیلوگرم وارد کنید.";
        public const string WasteKilogramsOutOfRange = "ضایعات باید بین صفر و وزن خالص باشد.";
        public const string WastePercentRequired = "درصد ضایعات را وارد کنید.";
        public const string WastePercentOutOfRange = "درصد ضایعات باید بین ۰ و ۱۰۰ باشد.";
        public const string WastePercentTooManyDecimals = "درصد ضایعات حداکثر دو رقم اعشار دارد.";
        public const string PriceMustNotBeNegative = "قیمت نمی‌تواند منفی باشد.";
        public const string TotalAmountRequired = "مبلغ کل را وارد کنید.";
        public const string TotalAmountMustNotBeNegative = "مبلغ کل نمی‌تواند منفی باشد.";
        public const string DescriptionTooLong = "توضیحات حداکثر ۵۰۰ نویسه است.";
    }
}
