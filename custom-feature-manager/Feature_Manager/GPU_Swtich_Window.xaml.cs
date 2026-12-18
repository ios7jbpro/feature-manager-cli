using System.Management;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Forms;
using System.Windows.Input;
using System.Windows.Markup;
using UC_Dynamic;

namespace Feature_Manager;

public partial class GPU_Swtich_Window : Window, IComponentConnector
{
	public bool returnValue = false;

	public bool bool_SetShutdown = true;

	public bool bool_TwiceRestart = false;

	private bool vgaType = true;

	private bool new_GPU_Switch = false;

	public int currentGPU_Switch_Status = 0;

	public bool VGAType
	{
		get
		{
			return vgaType;
		}
		set
		{
			vgaType = value;
			loadCurrentXMLFile();
		}
	}

	public bool New_GPU_Switch
	{
		get
		{
			return new_GPU_Switch;
		}
		set
		{
			new_GPU_Switch = value;
		}
	}

	public int CurrentGPU_Switch_Status
	{
		get
		{
			return currentGPU_Switch_Status;
		}
		set
		{
			currentGPU_Switch_Status = value;
			if (New_GPU_Switch)
			{
				switch (currentGPU_Switch_Status)
				{
				case 2:
				{
					string text4 = (string)TryFindResource("stingIntegrated2");
					string text5 = (string)TryFindResource("stingIntegrated1");
					lbl_gw_content.Text = text5 + "\n" + text4;
					break;
				}
				case 0:
				{
					string text3 = (string)TryFindResource("MSHybridItem");
					lbl_gw_content.Text = text3;
					break;
				}
				case 1:
				{
					string text = (string)TryFindResource("String_GPU_Switch1");
					string text2 = (string)TryFindResource("DiscreteItem");
					lbl_gw_content.Text = text2 + " " + text;
					break;
				}
				}
			}
		}
	}

	public GPU_Swtich_Window()
	{
		InitializeComponent();
		C_Localization.ChangeToSelectedLanguage(C_Localization.GetCurrentUILanguageResourceName(), this);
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
		double num5 = 600.0 * (num / 1920.0) / num3;
		double num6 = 260.0 * (num / 1920.0) / num3;
		Width = num5;
		Height = num6;
		Left = (primaryScreenWidth - num5) / 2.0;
		Top = (primaryScreenHeight - num6) / 2.0;
	}

	private void button_Click(object sender, RoutedEventArgs e)
	{
		returnValue = ((System.Windows.Controls.Button)sender).Name == "btn_OK";
		Close();
	}

	private void loadCurrentXMLFile()
	{
		if (VGAType)
		{
			string text = (string)TryFindResource("MSHybridItem");
			lbl_gw_content.Text = text;
		}
		else
		{
			string text2 = (string)TryFindResource("DiscreteItem");
			lbl_gw_content.Text = text2;
		}
	}

	public bool GetPNPDeviceName(string strSQL_where)
	{
		strSQL_where = ((!string.IsNullOrEmpty(strSQL_where)) ? ("SELECT Name FROM Win32_PnPEntity where Name like '%" + strSQL_where + "%'") : "SELECT Name FROM Win32_PnPEntity");
		try
		{
			using ManagementObjectSearcher managementObjectSearcher = new ManagementObjectSearcher("root\\CIMV2", strSQL_where);
			using ManagementObjectCollection.ManagementObjectEnumerator managementObjectEnumerator = managementObjectSearcher.Get().GetEnumerator();
			if (managementObjectEnumerator.MoveNext())
			{
				ManagementObject managementObject = (ManagementObject)managementObjectEnumerator.Current;
				return true;
			}
		}
		catch
		{
		}
		return false;
	}

	private void Grid_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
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
}
