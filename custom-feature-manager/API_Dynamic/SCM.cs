using System;
using System.Management;
using System.Runtime.InteropServices;
using System.Threading;

namespace API_Dynamic;

internal class SCM
{
	public enum ControlType
	{
		TurboBattery,
		TouchPad,
		WebCam,
		WLAN,
		BlueTooth,
		DeviceKey,
		SCM_Install,
		Graphics_switch,
		S5_Wakeup_time,
		Keyboard_Lock,
		ECO_switch,
		Set_Volume
	}

	private static IMediaRadioManager WLanIMediaRadioManager;

	private static IMediaRadioManager BluetoothIMediaRadioManager;

	[DllImport("kernel32.dll", SetLastError = true)]
	public static extern bool CallNamedPipe(string lpNamedPipeName, IntPtr lpInBuffer, uint nInBufferSize, IntPtr lpOutBuffer, uint nOutBufferSize, out uint lpBytesRead, uint nTimeOut);

	internal static int LoadDevicePowerState()
	{
		int num = 0;
		int num2 = 0;
		try
		{
			bool flag = false;
			bool flag2 = false;
			string text = "root\\WMI:Q:MSI_Device:Device:" + 0;
			IntPtr intPtr = Marshal.StringToHGlobalAnsi(text);
			IntPtr intPtr2 = Marshal.AllocHGlobal(360);
			int num3 = 0;
			uint lpBytesRead;
			while (!flag2 && num3 < 10)
			{
				num3++;
				flag2 = CallNamedPipe("\\\\.\\pipe\\simple", intPtr, (uint)(text.Length + 1), intPtr2, 360u, out lpBytesRead, 0u);
			}
			string s = Marshal.PtrToStringAnsi(intPtr2);
			Marshal.FreeHGlobal(intPtr);
			Marshal.FreeHGlobal(intPtr2);
			int result = 0;
			if (!(flag = int.TryParse(s, out result)))
			{
				return -1;
			}
			num2 = result;
			text = "root\\WMI:Q:MSI_Device:Device:" + 2;
			intPtr = Marshal.StringToHGlobalAnsi(text);
			intPtr2 = Marshal.AllocHGlobal(360);
			num3 = 0;
			flag2 = false;
			while (!flag2 && num3 < 10)
			{
				num3++;
				flag2 = CallNamedPipe("\\\\.\\pipe\\simple", intPtr, (uint)(text.Length + 1), intPtr2, 360u, out lpBytesRead, 0u);
			}
			s = Marshal.PtrToStringAnsi(intPtr2);
			Marshal.FreeHGlobal(intPtr);
			Marshal.FreeHGlobal(intPtr2);
			int.TryParse(s, out result);
			num2 += result << 8;
		}
		catch (ManagementException)
		{
			return -1;
		}
		return num2;
	}

	public static int LoadWMIValue(string WMIClass, int index)
	{
		int result = -1;
		try
		{
			bool flag = false;
			string text = "";
			switch (WMIClass)
			{
			case "MSI_Device":
				text = "root\\WMI:Q:MSI_Device:Device:" + index;
				break;
			case "MSI_System":
				text = "root\\WMI:Q:MSI_System:System:" + index;
				break;
			case "MSI_Software":
				text = "root\\WMI:Q:MSI_Software:Software:" + index;
				break;
			}
			IntPtr intPtr = Marshal.StringToHGlobalAnsi(text);
			IntPtr intPtr2 = Marshal.AllocHGlobal(360);
			bool flag2 = CallNamedPipe("\\\\.\\pipe\\simple", intPtr, (uint)(text.Length + 1), intPtr2, 360u, out var lpBytesRead, 0u);
			int num = 0;
			while (!flag2 && num < 6)
			{
				Thread.Sleep(500);
				flag2 = CallNamedPipe("\\\\.\\pipe\\simple", intPtr, (uint)(text.Length + 1), intPtr2, 360u, out lpBytesRead, 0u);
				num++;
			}
			if (!flag2)
			{
				return -1;
			}
			string s = Marshal.PtrToStringAnsi(intPtr2);
			Marshal.FreeHGlobal(intPtr);
			Marshal.FreeHGlobal(intPtr2);
			int result2 = 0;
			if (flag = int.TryParse(s, out result2))
			{
				result = result2;
			}
		}
		catch (ManagementException)
		{
		}
		return result;
	}

	internal static void SetWMIValue(string CT, bool OnOff, int int_Volume = 0)
	{
		int num = 0;
		int index = -1;
		string text = "";
		switch (CT)
		{
		case "Webcam":
			index = 0;
			text = "Device";
			num = LoadWMIValue("MSI_Device", index);
			if (num == -1)
			{
				return;
			}
			num = (OnOff ? (num | 2) : (num & 0xFD));
			break;
		case "Graphics_switch":
			index = 4;
			text = "System";
			num = LoadWMIValue("MSI_System", index);
			if (num == -1)
			{
				return;
			}
			num &= 0xFC;
			num |= 1;
			break;
		case "S5_Wakeup_time":
			index = 2;
			text = "System";
			num = 2;
			break;
		}
		try
		{
			if (text != "")
			{
				string text2 = "root\\WMI:S:MSI_" + text + ":" + text + ":" + index + ":" + num;
				IntPtr intPtr = Marshal.StringToHGlobalAnsi(text2);
				IntPtr intPtr2 = Marshal.AllocHGlobal(360);
				CallNamedPipe("\\\\.\\pipe\\simple", intPtr, (uint)(text2.Length + 1), intPtr2, 360u, out var _, 0u);
				Marshal.FreeHGlobal(intPtr);
				Marshal.FreeHGlobal(intPtr2);
			}
		}
		catch
		{
		}
	}
}
