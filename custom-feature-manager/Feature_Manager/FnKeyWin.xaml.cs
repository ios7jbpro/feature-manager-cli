using System.Windows;
using System.Windows.Forms;
using System.Windows.Markup;
using UC_Dynamic;

namespace Feature_Manager;

public partial class FnKeyWin : Window, IComponentConnector
{
	public bool user_OK = true;

	public FnKeyWin()
	{
		InitializeComponent();
		C_Localization.ChangeToSelectedLanguage(C_Localization.GetCurrentUILanguageResourceName(), this);
	}

	public void CheckLocation(bool isCheck)
	{
		if (!isCheck)
		{
			uxRightWinimg.Visibility = Visibility.Visible;
		}
		else
		{
			uxLeftWinimg.Visibility = Visibility.Visible;
		}
		SizeChange();
	}

	private void SizeChange()
	{
		double num = Screen.PrimaryScreen.Bounds.Width;
		double num2 = Screen.PrimaryScreen.Bounds.Height;
		double primaryScreenWidth = SystemParameters.PrimaryScreenWidth;
		double primaryScreenHeight = SystemParameters.PrimaryScreenHeight;
		double num3 = num / primaryScreenWidth;
		double num4 = num2 / primaryScreenHeight;
		double num5 = 490.0 * (num / 1920.0) / num3;
		double num6 = 230.0 * (num / 1920.0) / num3;
		Width = num5;
		Height = num6;
		Left = (primaryScreenWidth - num5) / 2.0;
		Top = (primaryScreenHeight - num6) / 2.0;
	}

	private void button_Click(object sender, RoutedEventArgs e)
	{
		Close();
	}

	private void Btn_Cancel_Click(object sender, RoutedEventArgs e)
	{
		user_OK = false;
		Close();
	}
}
