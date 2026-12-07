// SPDX-FileCopyrightText: 2026 Astro
// SPDX-License-Identifier: PolyForm-Noncommercial-1.0.0
// SPDX-FileComment: Community Funding Additional Permission applies; see COMMUNITY-FUNDING-PERMISSION.md.

using Content.Client.UserInterface.Controls;
using Content.Shared._NC.Bank.Loans;
using Robust.Client.UserInterface;
using Robust.Client.UserInterface.Controls;

namespace Content.Client._NC.Bank.Loans;

public sealed class NCLoanSharkBoundUserInterface(EntityUid owner, Enum uiKey) : BoundUserInterface(owner, uiKey)
{
    private FancyWindow? _window;
    private NCLoanPanel? _panel;
    private Label? _hint;

    protected override void Open()
    {
        base.Open();
        _window = this.CreateWindow<FancyWindow>();
        _window.SetSize = new System.Numerics.Vector2(400, 300);
        _hint = new Label { FontColorOverride = Color.FromHex("#888888") };
        _panel = new NCLoanPanel();
        var box = new BoxContainer
        {
            Orientation = BoxContainer.LayoutOrientation.Vertical,
            Margin = new Thickness(10),
            SeparationOverride = 8,
        };
        box.AddChild(_hint);
        box.AddChild(_panel);
        _window.ContentsContainer.AddChild(box);
        _panel.OnBorrow += amount => SendMessage(new NCLoanBorrowMessage(amount));
        _panel.OnRepay += amount => SendMessage(new NCLoanRepayMessage(amount));
    }

    protected override void UpdateState(BoundUserInterfaceState state)
    {
        base.UpdateState(state);
        if (state is not NCLoanSharkUiState shark || _window == null)
            return;

        _window.Title = shark.Shark;
        _hint!.Text = Loc.GetString("nc-loan-shark-hint");
        _panel!.UpdateState(shark.Loan, true, shark.CashInHand);
    }
}
