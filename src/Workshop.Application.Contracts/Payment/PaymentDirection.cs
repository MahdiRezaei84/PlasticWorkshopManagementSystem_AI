namespace Workshop.Application.Contracts.Payment
{
    // Paid = the workshop gave the money to the person. Received = the workshop got the money from the person.
    // It lives in Contracts (not in Domain) because the forms and the search send it too.
    public enum PaymentDirection
    {
        Paid = 1,
        Received = 2
    }
}
