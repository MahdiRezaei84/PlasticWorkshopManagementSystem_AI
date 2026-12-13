using _0_Framework.Application;
using MudBlazor;

namespace Workshop.Web.Services
{
    // Shows operation messages (PRD §9). The text always comes from OperationResult.Message;
    // this class only decides how the Snackbar looks and how long it stays.
    public class UiNotifier
    {
        public const int SuccessDurationMilliseconds = 3000;
        public const int DeleteDurationMilliseconds = 5000;
        public const string RestoreButtonText = "برگرداندن";

        private readonly ISnackbar _snackbar;

        public UiNotifier(ISnackbar snackbar)
        {
            _snackbar = snackbar;
        }

        #region show result
        public void ShowResult(OperationResult result)
        {
            if (result.IsSucceeded)
                ShowSuccess(result.Message);
            else
                ShowFailure(result.Message);
        }
        #endregion

        #region show success
        public void ShowSuccess(string message)
        {
            _snackbar.Add(message, Severity.Success, options =>
            {
                options.Icon = Icons.Material.Rounded.CheckCircle;
                options.VisibleStateDuration = SuccessDurationMilliseconds;
            });
        }
        #endregion

        #region show failure
        public void ShowFailure(string message)
        {
            _snackbar.Add(message, Severity.Error, options =>
            {
                options.Icon = Icons.Material.Rounded.Warning;
                options.RequireInteraction = true;
                options.ShowCloseIcon = true;
            });
        }
        #endregion

        #region show deleted
        // A failed delete shows the normal failure message. A successful delete shows
        // a Snackbar with a "Restore" button; clicking it calls restore.
        public void ShowDeleted(OperationResult result, Action restore)
        {
            if (!result.IsSucceeded)
            {
                ShowFailure(result.Message);
                return;
            }

            _snackbar.Add(result.Message, Severity.Normal, options =>
            {
                options.Icon = Icons.Material.Rounded.DeleteOutline;
                options.VisibleStateDuration = DeleteDurationMilliseconds;
                options.Action = RestoreButtonText;
                options.ActionColor = Color.Inherit;
                options.OnClick = snackbar =>
                {
                    restore();
                    return Task.CompletedTask;
                };
            });
        }
        #endregion
    }
}
