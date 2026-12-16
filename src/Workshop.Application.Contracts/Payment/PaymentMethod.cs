namespace Workshop.Application.Contracts.Payment
{
    // How the money moved. Cheque is only for receipts, recorded once the money has reached the account.
    // Discount is the forgiven remainder of an account: it is not chosen in the payment form, the service adds it (T12.2).
    public enum PaymentMethod
    {
        Cash = 1,
        CardTransfer = 2,
        Cheque = 3,
        Discount = 4
    }
}
