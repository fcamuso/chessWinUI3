using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Shapes;
using Microsoft.Extensions.DependencyInjection;
using System.ComponentModel;
using Windows.UI;
using ChessApp_UI.ViewModels;

namespace ChessApp_UI.Controls;

public sealed partial class BoardControl : UserControl
{
    // Palette Legno Pregiato con Gradienti Realistici e Finitura Intarsiata 3D
    private static readonly LinearGradientBrush LightWoodBrush = new()
    {
        StartPoint = new Windows.Foundation.Point(0, 0),
        EndPoint = new Windows.Foundation.Point(1, 1),
        GradientStops = new GradientStopCollection
        {
            new GradientStop { Color = Color.FromArgb(255, 249, 238, 217), Offset = 0.0 },
            new GradientStop { Color = Color.FromArgb(255, 235, 210, 176), Offset = 0.4 },
            new GradientStop { Color = Color.FromArgb(255, 223, 190, 147), Offset = 0.8 },
            new GradientStop { Color = Color.FromArgb(255, 213, 176, 130), Offset = 1.0 }
        }
    };

    private static readonly LinearGradientBrush DarkWoodBrush = new()
    {
        StartPoint = new Windows.Foundation.Point(0, 0),
        EndPoint = new Windows.Foundation.Point(1, 1),
        GradientStops = new GradientStopCollection
        {
            new GradientStop { Color = Color.FromArgb(255, 135, 81, 44), Offset = 0.0 },
            new GradientStop { Color = Color.FromArgb(255, 109, 62, 30), Offset = 0.35 },
            new GradientStop { Color = Color.FromArgb(255, 89, 48, 21), Offset = 0.75 },
            new GradientStop { Color = Color.FromArgb(255, 69, 35, 13), Offset = 1.0 }
        }
    };

    private static readonly LinearGradientBrush SelectedBrush = new()
    {
        StartPoint = new Windows.Foundation.Point(0, 0),
        EndPoint = new Windows.Foundation.Point(1, 1),
        GradientStops = new GradientStopCollection
        {
            new GradientStop { Color = Color.FromArgb(255, 255, 236, 179), Offset = 0.0 },
            new GradientStop { Color = Color.FromArgb(255, 255, 179, 0), Offset = 1.0 }
        }
    };

    private static readonly LinearGradientBrush LastMoveBrush = new()
    {
        StartPoint = new Windows.Foundation.Point(0, 0),
        EndPoint = new Windows.Foundation.Point(1, 1),
        GradientStops = new GradientStopCollection
        {
            new GradientStop { Color = Color.FromArgb(255, 220, 231, 117), Offset = 0.0 },
            new GradientStop { Color = Color.FromArgb(255, 158, 157, 36), Offset = 1.0 }
        }
    };

    private static readonly LinearGradientBrush CheckBrush = new()
    {
        StartPoint = new Windows.Foundation.Point(0, 0),
        EndPoint = new Windows.Foundation.Point(1, 1),
        GradientStops = new GradientStopCollection
        {
            new GradientStop { Color = Color.FromArgb(255, 255, 82, 82), Offset = 0.0 },
            new GradientStop { Color = Color.FromArgb(255, 198, 40, 40), Offset = 1.0 }
        }
    };

    private static readonly LinearGradientBrush SuggestedBrush = new()
    {
        StartPoint = new Windows.Foundation.Point(0, 0),
        EndPoint = new Windows.Foundation.Point(1, 1),
        GradientStops = new GradientStopCollection
        {
            new GradientStop { Color = Color.FromArgb(255, 64, 196, 255), Offset = 0.0 },
            new GradientStop { Color = Color.FromArgb(255, 0, 145, 234), Offset = 1.0 }
        }
    };

    // Bordi 3D Incastonati
    private static readonly SolidColorBrush DarkBorderBrush = new(Color.FromArgb(255, 52, 26, 9));
    private static readonly SolidColorBrush LightBorderBrush = new(Color.FromArgb(255, 198, 160, 115));

    // Colori 3D Pezzi
    private static readonly SolidColorBrush WhitePieceBrush = new(Color.FromArgb(255, 255, 253, 246)); // Avorio caldo lucido
    private static readonly SolidColorBrush BlackPieceBrush = new(Color.FromArgb(255, 22, 19, 17));     // Ebano ossidiana profondo
    private static readonly SolidColorBrush PieceShadowBrush = new(Color.FromArgb(120, 0, 0, 0));       // Ombra 3D d'appoggio

    public BoardViewModel ViewModel { get; set; }

    public BoardControl()
    {
        InitializeComponent();
        ViewModel = App.Current.Host.Services.GetRequiredService<BoardViewModel>();
        DataContext = ViewModel;

        Loaded += OnLoaded;
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        BuildGrid();
    }

    private void BuildGrid()
    {
        ChessGrid.Children.Clear();
        ChessGrid.RowDefinitions.Clear();
        ChessGrid.ColumnDefinitions.Clear();

        for (int i = 0; i < 8; i++)
        {
            ChessGrid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
            ChessGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        }

        foreach (var cell in ViewModel.Cells)
        {
            var squareBtn = CreateSquareButton(cell);
            Grid.SetRow(squareBtn, 7 - cell.Position.Rank);
            Grid.SetColumn(squareBtn, cell.Position.File);
            ChessGrid.Children.Add(squareBtn);
        }
    }

    private Button CreateSquareButton(BoardCellViewModel cell)
    {
        var grid = new Grid();

        // 1. Livello Ombra 3D del Pezzo (Dà profondità e stacco reale dalla scacchiera)
        var shadowText = new TextBlock
        {
            Text = cell.PieceGlyph,
            FontSize = 54,
            FontFamily = new FontFamily("Segoe UI Symbol, Segoe UI Emoji, Arial"),
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            Foreground = PieceShadowBrush,
            Margin = new Thickness(3, 4, 0, 0)
        };
        grid.Children.Add(shadowText);

        // 2. Livello Pezzo Principale (Avorio Scanalato / Ebano Lucido)
        var pieceText = new TextBlock
        {
            Text = cell.PieceGlyph,
            FontSize = 54,
            FontFamily = new FontFamily("Segoe UI Symbol, Segoe UI Emoji, Arial"),
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            Foreground = cell.IsWhitePiece ? WhitePieceBrush : BlackPieceBrush
        };
        grid.Children.Add(pieceText);

        // 3. Pallino Guida 3D per Mosse Possibili
        var moveDot = new Ellipse
        {
            Width = 20,
            Height = 20,
            Fill = new SolidColorBrush(Color.FromArgb(130, 0, 0, 0)),
            Stroke = new SolidColorBrush(Color.FromArgb(90, 255, 255, 255)),
            StrokeThickness = 2,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            Visibility = cell.IsPossibleMove ? Visibility.Visible : Visibility.Collapsed
        };
        grid.Children.Add(moveDot);

        var btn = new Button
        {
            HorizontalAlignment = HorizontalAlignment.Stretch,
            VerticalAlignment = VerticalAlignment.Stretch,
            HorizontalContentAlignment = HorizontalAlignment.Center,
            VerticalContentAlignment = VerticalAlignment.Center,
            Padding = new Thickness(0),
            Margin = new Thickness(0),
            BorderThickness = new Thickness(1.5),
            BorderBrush = cell.IsDarkSquare ? DarkBorderBrush : LightBorderBrush,
            CornerRadius = new CornerRadius(2),
            Content = grid,
            Background = GetSquareBackground(cell)
        };

        // Aggiornamento reattivo al cambio di proprietà
        cell.PropertyChanged += (s, e) =>
        {
            if (e.PropertyName == nameof(BoardCellViewModel.PieceGlyph) || e.PropertyName == nameof(BoardCellViewModel.IsWhitePiece))
            {
                shadowText.Text = cell.PieceGlyph;
                pieceText.Text = cell.PieceGlyph;
                pieceText.Foreground = cell.IsWhitePiece ? WhitePieceBrush : BlackPieceBrush;
            }
            if (e.PropertyName == nameof(BoardCellViewModel.IsPossibleMove))
            {
                moveDot.Visibility = cell.IsPossibleMove ? Visibility.Visible : Visibility.Collapsed;
            }
            if (e.PropertyName is nameof(BoardCellViewModel.IsSelected) or nameof(BoardCellViewModel.IsLastMove) 
                or nameof(BoardCellViewModel.IsDarkSquare) or nameof(BoardCellViewModel.IsInCheck) or nameof(BoardCellViewModel.IsSuggested))
            {
                btn.Background = GetSquareBackground(cell);
            }
        };

        // Click singolo
        btn.Click += async (s, e) =>
        {
            await ViewModel.SelectCellCommand.ExecuteAsync(cell);
        };

        // Doppio click
        btn.DoubleTapped += (s, e) =>
        {
            ViewModel.DoubleClickCell(cell);
        };

        return btn;
    }

    private Brush GetSquareBackground(BoardCellViewModel cell)
    {
        if (cell.IsInCheck) return CheckBrush;
        if (cell.IsSuggested) return SuggestedBrush;
        if (cell.IsSelected) return SelectedBrush;
        if (cell.IsLastMove) return LastMoveBrush;
        return cell.IsDarkSquare ? DarkWoodBrush : LightWoodBrush;
    }
}
