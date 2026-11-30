using Microsoft.AspNetCore.Components;
using MudBlazor;
using SynapseAdmin.Components.Shared;
using SynapseAdmin.Models.ViewModels;
using SynapseAdmin.Extensions;
using SynapseAdmin.Interfaces;

namespace SynapseAdmin.Components.Pages
{
    public partial class Users
    {
        [Inject]
        public IMatrixSessionService MatrixSession { get; set; } = null!;
        [Inject]
        public IUserService UserService { get; set; } = null!;
        [Inject]
        public ISnackbar Snackbar { get; set; } = null!;
        [Inject]
        public IDialogService DialogService { get; set; } = null!;
        [Inject]
        public ITimeZoneService TimeZoneService { get; set; } = null!;

        private MudTable<UserListViewModel>? table;
        private int? totalUsers;
        private string? _searchTerm;

        protected override Task OnInitializedAsync() => TimeZoneService.InitializeAsync();

        private async Task ReloadTable()
        {
            if (table != null)
            {
                await table.ReloadServerData();
            }
        }

        private async Task OnSearchChanged(string text)
        {
            _searchTerm = text;
            await ReloadTable();
        }

        private async Task OpenCreateUserDialog()
        {
            var options = DialogPresets.Small();
            var dialog = await DialogService.ShowAsync<UserCreateDialog>(L["CreateUser"], options);
            var result = await dialog.Result;

            if (result != null && !result.Canceled)
            {
                await ReloadTable();
            }
        }

        private async Task<TableData<UserListViewModel>> ServerReload(TableState state, CancellationToken token)
        {
            var offset = state.Page * state.PageSize;
            var orderBy = state.SortLabel ?? "name";

            var result = await UserService.GetUserListAsync(offset, state.PageSize, orderBy, state.SortDirection, _searchTerm, token: token);

            // A newer load replaced this one (MudTable cancelled its token and drops its rows): its count and failure
            // no longer belong to the shown list (#624).
            if (token.IsCancellationRequested) return new TableData<UserListViewModel>() { TotalItems = 0, Items = [] };

            if (result.Success && result.Data != default)
            {
                totalUsers = result.Data.Total;
                StateHasChanged();
                return new TableData<UserListViewModel>() { TotalItems = result.Data.Total, Items = result.Data.Users };
            }

            Snackbar.ShowFailure(result);

            return new TableData<UserListViewModel>() { TotalItems = 0, Items = new List<UserListViewModel>() };
        }

    }
}
