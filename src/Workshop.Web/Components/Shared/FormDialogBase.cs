using System.Text.Json;
using _0_Framework.Application;
using Microsoft.AspNetCore.Components;
using MudBlazor;
using Workshop.Web.Services;

namespace Workshop.Web.Components.Shared
{
    // Base class of every XxxFormDialog (PRD §11.5). A form dialog:
    // - inherits this class (@inherits FormDialogBase) and wraps its fields in <FormDialogFrame Form="this">;
    // - gives Title, FormModel (its CreateXxx or EditXxx) and SaveForm() (calls IXxxApplication);
    // - loads its model in OnInitialized and then calls MarkAsUnchanged();
    // - puts AutoFocus="true" on its first field and Immediate="true" on text fields (so Ctrl+Enter saves the latest text);
    // - shows field errors with Error="HasError(nameof(...))" ErrorText="ErrorFor(nameof(...))".
    // FormDialogLauncher opens it; Id = 0 means "add", any other Id means "edit".
    public abstract class FormDialogBase : ComponentBase
    {
        private const string DiscardTitle = "تغییرات ذخیره نشده";
        private const string DiscardMessage = "تغییراتی که داده‌اید ذخیره نشده است. از آن‌ها صرف‌نظر می‌کنید؟";
        private const string DiscardButtonText = "صرف‌نظر از تغییرات";

        private string _savedState = string.Empty;

        [CascadingParameter]
        protected IMudDialogInstance Dialog { get; set; }

        [Inject]
        protected IDialogService DialogService { get; set; }

        [Inject]
        protected UiNotifier Notifier { get; set; }

        [Parameter]
        public long Id { get; set; }

        // Set by FormDialogLauncher: refreshes the list after every successful save (also "Save and add another").
        [Parameter]
        public EventCallback<OperationResult> OnSaved { get; set; }

        public bool IsEdit => Id > 0;

        public bool IsSaving { get; private set; }

        public Dictionary<string, string> FieldErrors { get; private set; } = new Dictionary<string, string>();

        public abstract string Title { get; }

        // Add modals of loads, sales, payments and expenses override this to show "Save and add another".
        public virtual bool CanSaveAndAddAnother => false;

        protected abstract object FormModel { get; }

        protected abstract OperationResult SaveForm();

        // Called after "Save and add another" succeeds: put an empty model in FormModel.
        protected virtual void ResetForm()
        {
        }

        public bool HasChanges => JsonSerializer.Serialize(FormModel) != _savedState;

        public bool HasError(string fieldName) => FieldErrors.ContainsKey(fieldName);

        public string ErrorFor(string fieldName) => FieldErrors.TryGetValue(fieldName, out var error) ? error : null;

        protected void MarkAsUnchanged() => _savedState = JsonSerializer.Serialize(FormModel);

        #region save
        public void Save()
        {
            var result = TrySave();
            if (result is not null && result.IsSucceeded)
                Dialog.Close(DialogResult.Ok(result));
        }

        public void SaveAndAddAnother()
        {
            var result = TrySave();
            if (result is null || !result.IsSucceeded)
                return;

            ResetForm();
            MarkAsUnchanged();
            StateHasChanged();
        }

        // The Save button is disabled while saving, and a second click is ignored (no double submission).
        private OperationResult TrySave()
        {
            if (IsSaving)
                return null;

            IsSaving = true;
            var result = SaveForm();
            IsSaving = false;

            FieldErrors = result.FieldErrors;
            Notifier.ShowResult(result);
            if (result.IsSucceeded)
                OnSaved.InvokeAsync(result);

            // The buttons live in FormDialogFrame; redraw the form itself so field errors appear under the fields.
            StateHasChanged();
            return result;
        }
        #endregion

        #region close
        // Cancel, ×, Esc and the back button all come here. Returns true when the modal was closed.
        // Showing the confirmation is a MudDialog call, one of the allowed async exceptions.
        public async Task<bool> RequestClose()
        {
            if (HasChanges)
            {
                var discard = await ConfirmDialog.Show(DialogService, DiscardTitle, DiscardMessage, DiscardButtonText, Color.Error, Icons.Material.Rounded.EditOff);
                if (!discard)
                    return false;
            }

            Dialog.Cancel();
            return true;
        }
        #endregion
    }
}
