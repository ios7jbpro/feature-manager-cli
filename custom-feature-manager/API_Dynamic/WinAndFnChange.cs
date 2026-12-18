using System;
using System.Collections;
using System.Globalization;
using System.Management;
using System.Runtime.InteropServices;
using System.Threading;
using Feature_Manager;
using MSIWMIACPI2;
using NamedPipeClientLib;

namespace API_Dynamic;

internal class WinAndFnChange
{
	private const uint Flag_Of_WinAndFnKeyChange = 4227860671u;

	private static bool isChangeKey = false;

	private static bool isNewWinFnKeyFunction = true;

	private static bool bios_ChangeKey = false;

	internal static bool isSupport_QC3 = false;

	[DllImport("kernel32.dll", SetLastError = true)]
	private static extern bool CallNamedPipe(string lpNamedPipeName, IntPtr lpInBuffer, uint nInBufferSize, IntPtr lpOutBuffer, uint nOutBufferSize, out uint lpBytesRead, uint nTimeOut);

	[DllImport("UEFIVaribleDll.dll", CallingConvention = CallingConvention.Cdecl)]
	public static extern int GetUEFIVariableEx(string name, string guid, byte[] box);

	[DllImport("UEFIVaribleDll.dll", CallingConvention = CallingConvention.Cdecl)]
	public static extern bool SetUEFIVariableEx(string name, string guid, byte[] box, int len);

	internal static void SetValueInEC(string Name, int index, int value)
	{
		try
		{
			string text = "root\\WMI:S:MSI_" + Name + ":" + Name + ":" + index + ":" + value;
			IntPtr intPtr = Marshal.StringToHGlobalAnsi(text);
			IntPtr intPtr2 = Marshal.AllocHGlobal(360);
			bool flag = CallNamedPipe("\\\\.\\pipe\\simple", intPtr, (uint)(text.Length + 1), intPtr2, 360u, out var lpBytesRead, 0u);
			int num = 0;
			while (!flag && num < 10)
			{
				Thread.Sleep(500);
				flag = CallNamedPipe("\\\\.\\pipe\\simple", intPtr, (uint)(text.Length + 1), intPtr2, 360u, out lpBytesRead, 0u);
				num++;
			}
			Marshal.FreeHGlobal(intPtr);
			Marshal.FreeHGlobal(intPtr2);
		}
		catch (Exception)
		{
		}
	}

	public static uint MSI_App_Service_ReadMemoryEC(ulong ECRam)
	{
		bool readSuccess = false;
		bool flag = NativeNamedPipeClient.ConnectNamedPipeServer(IntPtr.Zero);
		try
		{
			uint result = NativeNamedPipeClient.ReadMemory(ECRam, out readSuccess);
			if (!readSuccess)
			{
				Thread.Sleep(1000);
				return NativeNamedPipeClient.ReadMemory(ECRam, out readSuccess);
			}
			return result;
		}
		catch
		{
			try
			{
				Thread.Sleep(2000);
				return NativeNamedPipeClient.ReadMemory(ECRam, out readSuccess);
			}
			catch
			{
			}
		}
		return 0u;
	}

	internal static int GetWMI_ValueInEC(string WMIClass, int index)
	{
		int num = 0;
		try
		{
			Thread.Sleep(500);
			bool flag = false;
			string text = WMIClass + index;
			IntPtr intPtr = Marshal.StringToHGlobalAnsi(text);
			IntPtr intPtr2 = Marshal.AllocHGlobal(360);
			bool flag2 = CallNamedPipe("\\\\.\\pipe\\simple", intPtr, (uint)(text.Length + 1), intPtr2, 360u, out var lpBytesRead, 0u);
			int num2 = 0;
			while (!flag2 && num2 < 6)
			{
				Thread.Sleep(500);
				flag2 = CallNamedPipe("\\\\.\\pipe\\simple", intPtr, (uint)(text.Length + 1), intPtr2, 360u, out lpBytesRead, 0u);
				num2++;
			}
			if (flag2)
			{
				string s = Marshal.PtrToStringAnsi(intPtr2);
				Marshal.FreeHGlobal(intPtr);
				Marshal.FreeHGlobal(intPtr2);
				int result = 0;
				if (flag = int.TryParse(s, NumberStyles.Integer, CultureInfo.InvariantCulture, out result))
				{
					return result;
				}
				return 0;
			}
			return 0;
		}
		catch (ManagementException)
		{
			return 0;
		}
	}

	internal static void Set_QC_Function(bool isChangeValue)
	{
		bool success = false;
		uint num = MSI_App_Service_ReadMemoryEC(4227860524uL, out success);
		if (success)
		{
			num = ((!isChangeValue) ? (num - 1) : (num + 1));
			MSI_App_Service_WriteMemory(4227860524uL, num);
		}
	}

	internal static bool Get_EC_Mem_Flag_Of_WinAndFnKeyChange()
	{
		if (App.isNewEC)
		{
			bool readSuccess = false;
			byte[] array = NativeNamedPipeClient.WMI2.Get_Data(232, out readSuccess);
			if (readSuccess)
			{
				return array[0].GetBit(4);
			}
		}
		BitArray bitArray = new BitArray(MSI_App_Service_ReadMemory(4227860671uL));
		return bitArray[4];
	}

	public static uint MSI_App_Service_ReadMemoryEC(ulong ECRam, out bool success)
	{
		success = true;
		bool readSuccess = false;
		bool flag = NativeNamedPipeClient.ConnectNamedPipeServer(IntPtr.Zero);
		try
		{
			uint result = NativeNamedPipeClient.ReadMemory(ECRam, out readSuccess);
			if (!readSuccess)
			{
				success = false;
				Thread.Sleep(1000);
				flag = NativeNamedPipeClient.ConnectNamedPipeServer(IntPtr.Zero);
				result = NativeNamedPipeClient.ReadMemory(ECRam, out readSuccess);
				if (readSuccess)
				{
					success = true;
				}
			}
			return result;
		}
		catch
		{
			try
			{
				Thread.Sleep(2000);
				uint result2 = NativeNamedPipeClient.ReadMemory(ECRam, out readSuccess);
				if (!readSuccess)
				{
					success = false;
				}
				return result2;
			}
			catch
			{
			}
		}
		success = false;
		return 0u;
	}

	public static byte[] MSI_App_Service_ReadMemory(ulong EcRamAddress)
	{
		bool readSuccess = false;
		bool flag = NativeNamedPipeClient.ConnectNamedPipeServer(IntPtr.Zero);
		uint value;
		try
		{
			value = NativeNamedPipeClient.ReadMemory(EcRamAddress, out readSuccess);
			int num = 0;
			while (!readSuccess && num++ < 3)
			{
				Thread.Sleep(1000);
				value = NativeNamedPipeClient.ReadMemory(EcRamAddress, out readSuccess);
			}
		}
		catch
		{
			value = 0u;
		}
		return BitConverter.GetBytes(value);
	}

	public static void MSI_App_Service_WriteMemory(ulong EcRamAddress, uint value)
	{
		bool flag = NativeNamedPipeClient.ConnectNamedPipeServer(IntPtr.Zero);
		try
		{
			bool flag2 = NativeNamedPipeClient.WriteMemory(EcRamAddress, value);
			int num = 0;
			while (!flag2 && num++ < 3)
			{
				Thread.Sleep(1000);
				NativeNamedPipeClient.WriteMemory(EcRamAddress, value);
			}
		}
		catch
		{
		}
	}
}
