using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Forms;
using System.Windows.Input;
using System.Windows.Markup;
using Microsoft.Win32;
using NamedPipeClientLib;
using UC_Dynamic;

namespace Feature_Manager;

public partial class Fan : Window, IComponentConnector
{
	private bool supportGPU = false;

	public Fan(bool isSupportGPU)
	{
		InitializeComponent();
		C_Localization.ChangeToSelectedLanguage(C_Localization.GetCurrentUILanguageResourceName(), this);
		supportGPU = isSupportGPU;
		LoadUserFan();
		if (isSupportGPU)
		{
			LoadUserGPU();
			string empty = string.Empty;
			try
			{
				empty = Registry.GetValue("HKEY_LOCAL_MACHINE\\SOFTWARE\\WOW6432Node\\MSI\\Feature Manager\\Component\\Base Module\\GeneralSetting", "Warning", "").ToString();
			}
			catch
			{
				empty = "";
			}
			if (empty == "1")
			{
				uxWarningGrid.Visibility = Visibility.Collapsed;
			}
		}
		else
		{
			uxFanSingleImg.Visibility = Visibility.Visible;
			uxWarningGrid.Visibility = Visibility.Collapsed;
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
		double num5 = 850.0 * (num / 1920.0) / num3;
		double num6 = 390.0 * (num / 1920.0) / num3;
		Width = num5;
		Height = num6;
		Left = (primaryScreenWidth - num5) / 2.0;
		Top = (primaryScreenHeight - num6) / 2.0;
	}

	private int RegeditValue(string key)
	{
		int result = 0;
		string empty = string.Empty;
		try
		{
			empty = Registry.GetValue("HKEY_LOCAL_MACHINE\\SOFTWARE\\WOW6432Node\\MSI\\Feature Manager\\Component\\Base Module\\Scenario", key, "").ToString();
		}
		catch
		{
			empty = "";
		}
		if (string.IsNullOrWhiteSpace(empty))
		{
			return 0;
		}
		if (int.TryParse(empty, out result))
		{
		}
		return result;
	}

	private void LoadUserGPU()
	{
		uxSlider1.Maximum = RegeditValue("GPU_VRAM_Maximum");
		uxSlider.Maximum = RegeditValue("GPU_Core_Maximum");
		uxSlider.Value = RegeditValue("High_GPU_Core");
		uxSlider1.Value = RegeditValue("High_GPU_VRAM");
	}

	private void LoadUserFan()
	{
		string empty = string.Empty;
		try
		{
			empty = Registry.GetValue("HKEY_LOCAL_MACHINE\\SOFTWARE\\WOW6432Node\\MSI\\Feature Manager\\Component\\Base Module\\Scenario", "High_Fan", "").ToString();
		}
		catch
		{
			empty = "";
		}
		string empty2 = string.Empty;
		try
		{
			empty2 = Registry.GetValue("HKEY_LOCAL_MACHINE\\SOFTWARE\\WOW6432Node\\MSI\\Feature Manager\\Component\\Base Module\\Scenario", "Default_Temp", "").ToString();
		}
		catch
		{
			empty2 = "";
		}
		checkStatus(empty2, empty);
	}

	private string[] changeTemp(string temp)
	{
		string[] array = temp.Split(';');
		int num = 0;
		int num2 = 0;
		for (int i = 0; i < 6; i++)
		{
			int num3 = int.Parse(array[i]);
			int num4 = num3 - num;
			if (num4 < 7)
			{
				array[i] = (num3 + 7 - num4).ToString();
				num = num3 + 7 - num4;
			}
			else
			{
				num = num3;
			}
			int num5 = int.Parse(array[i + 6]);
			num4 = num5 - num2;
			if (num4 < 7)
			{
				array[i + 6] = (num5 + 7 - num4).ToString();
				num2 = num5 + 7 - num4;
			}
			else
			{
				num2 = num5;
			}
		}
		if (num > 91)
		{
			int num6 = num - 90;
			for (int num7 = 5; num7 <= 0; num7--)
			{
				int num8 = int.Parse(array[num7]);
				num8 -= num6;
				if (num8 > 9)
				{
					array[num7] = num8.ToString();
				}
			}
		}
		if (num2 > 91)
		{
			int num9 = num2 - 90;
			for (int num10 = 5; num10 <= 0; num10--)
			{
				int num11 = int.Parse(array[num10 + 6]);
				num11 -= num9;
				if (num11 > 9)
				{
					array[num10 + 6] = num11.ToString();
				}
			}
		}
		return array;
	}

	private void checkStatus(string temp, string userFan)
	{
		string[] array = changeTemp(temp);
		string[] array2 = userFan.Split(';');
		for (int i = 0; i < 6; i++)
		{
			Grid grid = uxCPU_Grid.Children[i] as Grid;
			Slider slider = grid.Children[1] as Slider;
			Thickness thickness = default;
			thickness = grid.Margin;
			thickness.Left = (double)int.Parse(array[i]) * 3.7;
			grid.Margin = thickness;
			slider.Value = int.Parse(array2[i]);
			grid = uxGPU_Grid.Children[i] as Grid;
			slider = grid.Children[1] as Slider;
			thickness = default;
			thickness = grid.Margin;
			thickness.Left = (double)int.Parse(array[i + 6]) * 3.7;
			grid.Margin = thickness;
			slider.Value = int.Parse(array2[i + 6]);
		}
	}

	private void UxMainGrid_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
	{
		base.OnMouseLeftButtonDown(e);
		try
		{
			DragMove();
		}
		catch
		{
		}
	}

	private void UxCloseBtn_Click(object sender, RoutedEventArgs e)
	{
		Close();
	}

	private void UxDefaultBtn_Click(object sender, RoutedEventArgs e)
	{
		string empty = string.Empty;
		try
		{
			empty = Registry.GetValue("HKEY_LOCAL_MACHINE\\SOFTWARE\\WOW6432Node\\MSI\\Feature Manager\\Component\\Base Module\\Scenario", "Default_Fan", "").ToString();
		}
		catch
		{
			empty = "";
		}
		string empty2 = string.Empty;
		try
		{
			empty2 = Registry.GetValue("HKEY_LOCAL_MACHINE\\SOFTWARE\\WOW6432Node\\MSI\\Feature Manager\\Component\\Base Module\\Scenario", "Default_Temp", "").ToString();
		}
		catch
		{
			empty2 = "";
		}
		checkStatus(empty2, empty);
		if (supportGPU)
		{
			uxSlider1.Maximum = RegeditValue("GPU_VRAM_Maximum");
			uxSlider.Maximum = RegeditValue("GPU_Core_Maximum");
			uxSlider.Value = RegeditValue("GPU_Core_Preset");
			uxSlider1.Value = RegeditValue("GPU_VRAM_Preset");
		}
	}

	private void UxDiscardBtn_Click(object sender, RoutedEventArgs e)
	{
		if (supportGPU)
		{
			LoadUserGPU();
		}
		LoadUserFan();
	}

	private void UxSaveBtn_Click(object sender, RoutedEventArgs e)
	{
		string text = "";
		string text2 = "";
		for (int i = 0; i < 6; i++)
		{
			Grid grid = uxCPU_Grid.Children[i] as Grid;
			Slider slider = grid.Children[1] as Slider;
			text = text + slider.Value + ";";
			grid = uxGPU_Grid.Children[i] as Grid;
			slider = grid.Children[1] as Slider;
			text2 = text2 + slider.Value + ";";
		}
		text2 = text2.TrimEnd(';');
		string sNewValue = text + text2;
		bool flag = NativeNamedPipeClient.ConnectNamedPipeServer(IntPtr.Zero);
		bool flag2 = NativeNamedPipeClient.WriteRegistry(NativeNamedPipeClient.RegistryRoot.LocalMachine, "SOFTWARE\\WOW6432Node\\MSI\\Feature Manager\\Component\\Base Module\\Scenario", "High_Fan", sNewValue);
		flag2 = NativeNamedPipeClient.WriteRegistry(NativeNamedPipeClient.RegistryRoot.LocalMachine, "SOFTWARE\\WOW6432Node\\MSI\\Feature Manager\\Component\\Base Module\\Scenario", "High_GPU_Core", uxSlider.Value.ToString());
		flag2 = NativeNamedPipeClient.WriteRegistry(NativeNamedPipeClient.RegistryRoot.LocalMachine, "SOFTWARE\\WOW6432Node\\MSI\\Feature Manager\\Component\\Base Module\\Scenario", "High_GPU_VRAM", uxSlider1.Value.ToString());
		Close();
	}

	private void UxCoreRight_Click(object sender, RoutedEventArgs e)
	{
		if (!(uxSlider.Value >= uxSlider.Maximum))
		{
			uxSlider.Value++;
		}
	}

	private void UxCoreLeft_Click(object sender, RoutedEventArgs e)
	{
		if (!(uxSlider.Value <= 0.0))
		{
			uxSlider.Value--;
		}
	}

	private void UxVRAMLeft_Click(object sender, RoutedEventArgs e)
	{
		if (!(uxSlider1.Value <= 0.0))
		{
			uxSlider1.Value--;
		}
	}

	private void UxVRAVRight_Click(object sender, RoutedEventArgs e)
	{
		if (!(uxSlider1.Value >= uxSlider1.Maximum))
		{
			uxSlider1.Value++;
		}
	}

	private void UxOKBtn_Click(object sender, RoutedEventArgs e)
	{
		bool flag = NativeNamedPipeClient.ConnectNamedPipeServer(IntPtr.Zero);
		bool flag2 = NativeNamedPipeClient.WriteRegistry(NativeNamedPipeClient.RegistryRoot.LocalMachine, "SOFTWARE\\WOW6432Node\\MSI\\Feature Manager\\Component\\Base Module\\GeneralSetting", "Warning", "1");
		uxWarningGrid.Visibility = Visibility.Collapsed;
	}
}
