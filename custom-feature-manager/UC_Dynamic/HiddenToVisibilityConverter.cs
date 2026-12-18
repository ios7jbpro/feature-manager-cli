using System;
using System.Globalization;
using System.Windows;
using System.Windows.Data;

namespace UC_Dynamic;

public class HiddenToVisibilityConverter : IValueConverter
{
	public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
	{
		try
		{
			if ((Visibility)value == Visibility.Visible)
			{
				return Visibility.Collapsed;
			}
			return Visibility.Visible;
		}
		catch (Exception)
		{
			return Visibility.Visible;
		}
	}

	public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
	{
		throw new NotImplementedException();
	}
}
