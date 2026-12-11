using Microsoft.AspNetCore.Components;
using MudBlazor;
using SynapseAdmin.Components.Shared;
using SynapseAdmin.Extensions;
using SynapseAdmin.Interfaces;
using SynapseAdmin.Models.ViewModels;

namespace SynapseAdmin.Components.Pages
{
    public partial class RoomDirectory : IDisposable
    {
        [Inject]
        public IRoomService RoomService { get; set; } = null!;

        [Inject]
        public ISnackbar Snackbar { get; set; } = null!;

        [Inject]
        public IDialogService DialogService { get; set; } = null!;

        private bool _isLoading;
        private string? _searchTerm;
        private PublicRoomDirectoryViewModel? _directoryResult;
        private string? _since;
        private readonly Stack<string?> _history = new();
        private readonly CancellationTokenSource _cts = new();
        // Replaced on every load: a load that a newer one replaced (a search typed while it ran) drops its answer.
        private CancellationTokenSource? _loadCts;

        protected override async Task OnInitializedAsync()
        {
            await LoadDataAsync();
        }

        private async Task LoadDataAsync()
        {
            _loadCts?.Cancel();
            _loadCts?.Dispose();
            _loadCts = CancellationTokenSource.CreateLinkedTokenSource(_cts.Token);
            var token = _loadCts.Token;
            _isLoading = true;
            StateHasChanged();

            var result = await RoomService.GetPublicRoomsAsync(50, _since, _searchTerm, token);
            if (token.IsCancellationRequested) return;

            _isLoading = false;
            if (result.Success && result.Data != null)
            {
                _directoryResult = result.Data;
            }
            else
            {
                _directoryResult = null;
                Snackbar.ShowResult(result);
            }
            StateHasChanged();
        }

        private async Task OnSearchChanged(string text)
        {
            _searchTerm = text;
            _since = null;
            _history.Clear();
            await LoadDataAsync();
        }

        private bool CanGoBack => _history.Count > 0;
        private bool CanGoForward => !string.IsNullOrEmpty(_directoryResult?.NextBatch) && _directoryResult.Chunk.Count > 0;

        private async Task GoBackPage()
        {
            if (CanGoBack)
            {
                _since = _history.Pop();
                await LoadDataAsync();
            }
        }

        private async Task GoForwardPage()
        {
            if (CanGoForward && _directoryResult != null)
            {
                _history.Push(_since);
                _since = _directoryResult.NextBatch;
                await LoadDataAsync();
            }
        }

        private async Task OpenPublishRoomDialog()
        {
            var options = DialogPresets.SmallWithCloseButton();
            var dialog = await DialogService.ShowAsync<PublishRoomDialog>(L["PublishRoomToDirectory"], options);
            var result = await dialog.Result;

            if (result != null && !result.Canceled)
            {
                _since = null;
                _history.Clear();
                await LoadDataAsync();
            }
        }

        private async Task RemoveFromDirectoryAsync(string roomId)
        {
            bool? confirm = await DialogService.ShowMessageBoxAsync(
                L["RemoveFromDirectory"],
                L["RemoveFromDirectoryConfirmText"],
                yesText: L["Remove"].Value, cancelText: L["Cancel"].Value);

            if (confirm == true)
            {
                var result = await RoomService.SetRoomDirectoryVisibilityAsync(roomId, "private", _cts.Token);
                if (result.Success)
                {
                    Snackbar.Add(result.Message, Severity.Success);
                    await LoadDataAsync();
                }
                else
                {
                    Snackbar.ShowResult(result);
                }
            }
        }

        private async Task OpenManageAliasesDialog(string roomId, string? canonicalAlias)
        {
            var parameters = new DialogParameters<RoomAliasesDialog>
            {
                { x => x.RoomId, roomId },
                { x => x.CanonicalAlias, canonicalAlias }
            };

            var options = DialogPresets.MediumWithCloseButton();
            var dialog = await DialogService.ShowAsync<RoomAliasesDialog>(L["ManageAliases"], parameters, options);
            await dialog.Result;

            // Reload directory in case the canonical alias was modified or aliases changed
            await LoadDataAsync();
        }

        public void Dispose()
        {
            _cts.Cancel();
            _cts.Dispose();
            _loadCts?.Dispose();
        }
    }
}
