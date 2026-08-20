using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.Extensions.DependencyInjection;
using System;
using System.Linq;
using ChessApp_UI.ViewModels;
using ChessApp.Core.Models;

namespace ChessApp_UI;

public sealed partial class MainPage : Page
{
    public BoardViewModel BoardViewModel { get; }

    public MainPage()
    {
        InitializeComponent();
        BoardViewModel = App.Current.Host.Services.GetRequiredService<BoardViewModel>();
        DataContext = BoardViewModel;
    }

    private void OnLoadGameClicked(object sender, RoutedEventArgs e)
    {
        if (sender is Button btn && btn.Tag is GameState game)
        {
            BoardViewModel.LoadGameCommand.Execute(game);
        }
    }

    private async void OnDeleteGameClicked(object sender, RoutedEventArgs e)
    {
        if (sender is Button btn && btn.Tag is GameState game)
        {
            await BoardViewModel.DeleteGameCommand.ExecuteAsync(game);
        }
    }

    private void OnTimePresetChanged(object sender, SelectionChangedEventArgs e)
    {
        if (sender is ComboBox cb && cb.SelectedItem is ComboBoxItem item && item.Content is string preset)
        {
            BoardViewModel.ApplyTimePreset(preset);
        }
    }

    private void OnGameModeComboBoxChanged(object sender, SelectionChangedEventArgs e)
    {
        if (sender is ComboBox cb && cb.SelectedItem is ComboBoxItem item && item.Tag is string mode)
        {
            BoardViewModel.SetGameMode(mode);
        }
    }

    private void OnMoveHistoryClicked(object sender, RoutedEventArgs e)
    {
        if (sender is Button btn && btn.Tag is MoveHistoryItem item)
        {
            BoardViewModel.GoToMove(item);
        }
    }

    // --- MenuBar Event Handlers: Modalità ---
    private void OnSelectModePvE(object sender, RoutedEventArgs e) => BoardViewModel.SetGameMode("PvE");
    private void OnSelectModePvP(object sender, RoutedEventArgs e) => BoardViewModel.SetGameMode("PvP");
    private void OnSelectModeStudio(object sender, RoutedEventArgs e) => BoardViewModel.SetGameMode("Studio");

    // --- MenuBar Event Handlers: ELO ---
    private void SetElo(int elo)
    {
        var match = BoardViewModel.EloLevels.FirstOrDefault(l => l.Elo == elo);
        if (match != null) BoardViewModel.SelectedEloLevel = match;
    }

    private void OnSelectElo800(object sender, RoutedEventArgs e) => SetElo(800);
    private void OnSelectElo1200(object sender, RoutedEventArgs e) => SetElo(1200);
    private void OnSelectElo1500(object sender, RoutedEventArgs e) => SetElo(1500);
    private void OnSelectElo1800(object sender, RoutedEventArgs e) => SetElo(1800);
    private void OnSelectElo2200(object sender, RoutedEventArgs e) => SetElo(2200);
    private void OnSelectElo2500(object sender, RoutedEventArgs e) => SetElo(2500);
    private void OnSelectElo2800(object sender, RoutedEventArgs e) => SetElo(2800);

    // --- MenuBar Event Handlers: Tempo ---
    private void OnSelectTimeNone(object sender, RoutedEventArgs e) => BoardViewModel.ApplyTimePreset("Senza Tempo");
    private void OnSelectTime3m(object sender, RoutedEventArgs e) => BoardViewModel.ApplyTimePreset("3 min (Blitz)");
    private void OnSelectTime5m(object sender, RoutedEventArgs e) => BoardViewModel.ApplyTimePreset("5 min (Blitz)");
    private void OnSelectTime10m(object sender, RoutedEventArgs e) => BoardViewModel.ApplyTimePreset("10 min (Rapid)");

    private async void OnAboutClicked(object sender, RoutedEventArgs e)
    {
        var dialog = new ContentDialog
        {
            Title = "ChessApp WinUI 3",
            Content = "Applicazione Scacchi moderna realizzata in WinUI 3, MVVM Toolkit ed Entity Framework Core SQLite.\n\nSupporta:\n- Gioco contro computer con 7 livelli ELO (Dilettante -> GM)\n- Tempi di riflessione proporzionali\n- Modalità studio con analisi posizionale in tempo reale\n- Orologi di gioco (Blitz / Rapid / Senza tempo)\n- Cronologia interattiva e salvataggio su SQLite.",
            CloseButtonText = "OK",
            XamlRoot = this.XamlRoot
        };
        await dialog.ShowAsync();
    }
}
