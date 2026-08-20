using Microsoft.UI.Xaml.Data;
using Microsoft.UI.Xaml.Media;
using System;
using Windows.UI;
using ChessApp_UI.ViewModels;

namespace ChessApp_UI.Converters;

public class SquareColorConverter : IValueConverter
{
    private readonly SolidColorBrush _darkBrush = new(Color.FromArgb(255, 118, 150, 86));      // #769656 (Verde Scuro)
    private readonly SolidColorBrush _lightBrush = new(Color.FromArgb(255, 238, 238, 210));    // #EEEED2 (Crema Chiaro)
    private readonly SolidColorBrush _selectedBrush = new(Color.FromArgb(255, 247, 247, 105)); // #F7F769 (Giallo Selezione)
    private readonly SolidColorBrush _lastMoveBrush = new(Color.FromArgb(255, 187, 202, 67));  // #BBCA43 (Evidenziazione Ultima Mossa)

    public object Convert(object value, Type targetType, object parameter, string language)
    {
        if (value is bool isDark)
        {
            return isDark ? _darkBrush : _lightBrush;
        }
        return _lightBrush;
    }

    public object ConvertBack(object value, Type targetType, object parameter, string language)
    {
        throw new NotImplementedException();
    }
}
