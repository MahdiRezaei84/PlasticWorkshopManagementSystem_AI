namespace _0_Framework.Application
{
    public class OperationResult
    {
        public bool IsSucceeded { get; set; }
        public string Message { get; set; }
        public Dictionary<string, string> FieldErrors { get; set; }

        public OperationResult()
        {
            IsSucceeded = false;
            FieldErrors = new Dictionary<string, string>();
        }

        #region succeeded
        public OperationResult Succeeded(string message)
        {
            IsSucceeded = true;
            Message = message;
            return this;
        }
        #endregion

        #region failed
        public OperationResult Failed(string message)
        {
            IsSucceeded = false;
            Message = message;
            return this;
        }
        #endregion

        #region add field error
        public OperationResult AddFieldError(string fieldName, string error)
        {
            FieldErrors[fieldName] = error;
            return this;
        }
        #endregion
    }
}
