using System;
using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;
using System.Timers;
using System.Windows.Forms;
using Microsoft.Win32;
using NamedPipeClientLib;

namespace Dragon_Center.Controls.TuneMgr.SetFunction;

public class Shift
{
	public enum ECOModes
	{
		ECO_GAMMING,
		ECO_MOVIE,
		ECO_PRESENTATION,
		ECO_OFFICE,
		ECO_TURBOBATTERY,
		ECO_DISABLE,
		BALANCED,
		HIGH_PERFORMANCE,
		SAVING
	}

	public enum ShiftType
	{
		SportMode = 0,
		ComfortMode = 1,
		GreenMode = 2,
		ECO = 3,
		User = 4,
		None = -1
	}

	public enum ShiftModeCalcType
	{
		Active,
		Deactive,
		ChangeToCurrentShiftType
	}

	private bool _isNewEC = false;

	private bool m_bIsInitializing = true;

	public bool m_bIsResuming = false;

	public bool m_bIsShiftModeActivated = false;

	private int m_currentPowerSceme;

	private const int __MAX_ERROR_COUNT__ = 6;

	private static System.Timers.Timer aTimer;

	private bool m_bIsHavingAbilityToSupportShiftMode = false;

	private bool isSupportShiftMode = true;

	private ShiftType m_currentShiftType = ShiftType.ComfortMode;

	private bool m_bIsDcMode;

	private bool supportedIntelOverClock = false;

	private bool isS3 = false;

	private bool isMeetMode = false;

	private bool isFisrtStart = true;

	private string power_Options_GUID;

	public int CurrentPowerSceme
	{
		get
		{
			return m_currentPowerSceme;
		}
		set
		{
			m_currentPowerSceme = value;
		}
	}

	public bool IsShiftModeActivated
	{
		get
		{
			return m_bIsShiftModeActivated;
		}
		set
		{
			m_bIsShiftModeActivated = value;
			if (!m_bIsShiftModeActivated)
			{
				int shiftModeValueInEC = GetShiftModeValueInEC();
				shiftModeValueInEC = CalculateNewShiftModeValueInEC(shiftModeValueInEC, ShiftModeCalcType.Deactive);
				SetShiftModeValueInEC(shiftModeValueInEC);
				if (IsHavingAbilityToSupportShiftMode)
				{
					CurrentShiftType = ShiftType.None;
				}
			}
		}
	}

	public bool IsHavingAbilityToSupportShiftMode
	{
		get
		{
			return m_bIsHavingAbilityToSupportShiftMode;
		}
		set
		{
			m_bIsHavingAbilityToSupportShiftMode = value;
			if (value)
			{
				IsSupportShiftMode = true;
			}
			else
			{
				IsSupportShiftMode = false;
			}
		}
	}

	public bool IsSupportShiftMode
	{
		get
		{
			return isSupportShiftMode;
		}
		set
		{
			isSupportShiftMode = value;
			OnPropertyChanged("IsSupportShiftMode");
		}
	}

	public ShiftType CurrentShiftType
	{
		get
		{
			return m_currentShiftType;
		}
		set
		{
			if (!m_bIsInitializing)
			{
				m_currentShiftType = value;
				if (isS3)
				{
					aTimer.Enabled = false;
					aTimer.Enabled = true;
				}
				else
				{
					aTimer_Elapsed(null, null);
				}
			}
		}
	}

	public bool IsDcMode
	{
		get
		{
			return m_bIsDcMode;
		}
		set
		{
			m_bIsDcMode = value;
		}
	}

	public bool SupportedIntelOverClock
	{
		get
		{
			return supportedIntelOverClock;
		}
		set
		{
			supportedIntelOverClock = value;
			OnPropertyChanged("SupportedIntelOverClock");
		}
	}

	public bool IsS3
	{
		get
		{
			return isS3;
		}
		set
		{
			isS3 = value;
		}
	}

	public bool IsMeetMode
	{
		get
		{
			return isMeetMode;
		}
		set
		{
			isMeetMode = value;
		}
	}

	public string Power_Options_GUID
	{
		get
		{
			Process process = new Process();
			ProcessStartInfo processStartInfo = new ProcessStartInfo();
			processStartInfo.FileName = "cmd.exe";
			processStartInfo.RedirectStandardInput = true;
			processStartInfo.RedirectStandardOutput = true;
			processStartInfo.UseShellExecute = false;
			processStartInfo.WindowStyle = ProcessWindowStyle.Hidden;
			processStartInfo.CreateNoWindow = true;
			process.StartInfo = processStartInfo;
			process.Start();
			using (StreamWriter streamWriter = process.StandardInput)
			{
				if (streamWriter.BaseStream.CanWrite)
				{
					streamWriter.WriteLine("Powercfg -getactivescheme");
				}
			}
			string[] array = process.StandardOutput.ReadToEnd().Split(' ');
			bool flag = false;
			string[] array2 = array;
			foreach (string text in array2)
			{
				if (flag)
				{
					Guid result = default;
					Guid.TryParse(text, out result);
					return result.ToString();
				}
				if (text.Contains("GUID"))
				{
					flag = true;
				}
			}
			return power_Options_GUID.ToString();
		}
		set
		{
		}
	}

	public event PropertyChangedEventHandler PropertyChanged;

	[DllImport("kernel32.dll", SetLastError = true)]
	private static extern bool CallNamedPipe(string lpNamedPipeName, IntPtr lpInBuffer, uint nInBufferSize, IntPtr lpOutBuffer, uint nOutBufferSize, out uint lpBytesRead, uint nTimeOut);

	public Shift(bool isNewEC)
	{
		_isNewEC = isNewEC;
		bool flag = NativeNamedPipeClient.ConnectNamedPipeServer(IntPtr.Zero);
		int num = 0;
		while (!flag)
		{
			num++;
			SpinWait.SpinUntil(() => false, 1000);
			if (num == 10)
			{
				return;
			}
			flag = NativeNamedPipeClient.ConnectNamedPipeServer(IntPtr.Zero);
		}
		aTimer = new System.Timers.Timer(2000.0);
		aTimer.Elapsed += aTimer_Elapsed;
		aTimer.AutoReset = false;
		aTimer.Enabled = false;
		SystemEvents.PowerModeChanged += SystemEvents_PowerModeChanged;
	}

	private void aTimer_Elapsed(object sender, ElapsedEventArgs e)
	{
		aTimer.Enabled = false;
		if (m_currentShiftType != ShiftType.None && !m_bIsInitializing && !m_bIsResuming)
		{
			int shiftModeValueInEC = GetShiftModeValueInEC();
			shiftModeValueInEC = CalculateNewShiftModeValueInEC(shiftModeValueInEC, ShiftModeCalcType.ChangeToCurrentShiftType, isS3);
			isS3 = false;
			SetShiftModeValueInEC(shiftModeValueInEC);
		}
	}

	private void SystemEvents_PowerModeChanged(object sender, PowerModeChangedEventArgs e)
	{
		IsDcMode = SystemInformation.PowerStatus.PowerLineStatus == PowerLineStatus.Offline;
	}

	private void ChangeShiftTypeAccordingToAcDc()
	{
		if (IsHavingAbilityToSupportShiftMode)
		{
			if (m_bIsDcMode)
			{
				CurrentShiftType = ShiftType.None;
			}
			else
			{
				CurrentShiftType = GetShiftTypeFromConfigSettingInAcMode();
			}
		}
	}

	public ShiftType GetShiftTypeFromConfigSettingInAcMode()
	{
		return ShiftType.SportMode;
	}

	private int GetShiftModeValueInEC()
	{
		int result = -1;
		try
		{
			if (_isNewEC)
			{
				bool readSuccess = false;
				byte[] array = NativeNamedPipeClient.WMI2.Get_AP(0, out readSuccess);
				if (readSuccess)
				{
					result = array[2];
				}
			}
			else
			{
				int num = 7;
				string text = "MSI_System";
				Thread.Sleep(500);
				bool flag = false;
				string text2 = "root\\WMI:Q:MSI_System:System:" + num;
				IntPtr intPtr = Marshal.StringToHGlobalAnsi(text2);
				IntPtr intPtr2 = Marshal.AllocHGlobal(360);
				bool flag2 = CallNamedPipe("\\\\.\\pipe\\simple", intPtr, (uint)(text2.Length + 1), intPtr2, 360u, out var lpBytesRead, 0u);
				int num2 = 0;
				while (!flag2 && num2 < 6)
				{
					Thread.Sleep(500);
					flag2 = CallNamedPipe("\\\\.\\pipe\\simple", intPtr, (uint)(text2.Length + 1), intPtr2, 360u, out lpBytesRead, 0u);
					num2++;
				}
				if (!flag2)
				{
					return BuildShiftModeValueAccordingToCurrentSettings();
				}
				string s = Marshal.PtrToStringAnsi(intPtr2);
				Marshal.FreeHGlobal(intPtr);
				Marshal.FreeHGlobal(intPtr2);
				int result2 = 0;
				if (!(flag = int.TryParse(s, NumberStyles.Integer, CultureInfo.InvariantCulture, out result2)))
				{
					return BuildShiftModeValueAccordingToCurrentSettings();
				}
				result = result2;
			}
			return result;
		}
		catch
		{
			return BuildShiftModeValueAccordingToCurrentSettings();
		}
	}

	private int BuildShiftModeValueAccordingToCurrentSettings()
	{
		int num = 0;
		num = (IsHavingAbilityToSupportShiftMode ? (num | 0x80) : (num & 0x7F));
		num = (m_bIsShiftModeActivated ? (num | 0x40) : (num & 0xBF));
		num &= 0xC3;
		return (int)(num + m_currentShiftType);
	}

	private int CalculateNewShiftModeValueInEC(ShiftModeCalcType calcType)
	{
		return 0;
	}

	private int CalculateNewShiftModeValueInEC(int ShiftModeValueInEC)
	{
		ShiftModeValueInEC &= 0xC3;
		ShiftModeValueInEC |= 0x80;
		ShiftModeValueInEC |= 0x40;
		return ShiftModeValueInEC;
	}

	private int CalculateNewShiftModeValueInEC(int ShiftModeValueInEC, ShiftModeCalcType calcType, bool isS3 = false)
	{
		ShiftModeValueInEC &= 0xC3;
		switch (calcType)
		{
		case ShiftModeCalcType.Active:
			ShiftModeValueInEC |= 0x80;
			ShiftModeValueInEC |= 0x40;
			break;
		case ShiftModeCalcType.Deactive:
			ShiftModeValueInEC |= 0x80;
			ShiftModeValueInEC &= 0xBF;
			break;
		case ShiftModeCalcType.ChangeToCurrentShiftType:
			ShiftModeValueInEC |= 0xC0;
			ShiftModeValueInEC &= 0xFC;
			switch (m_currentShiftType)
			{
			case ShiftType.SportMode:
				ShiftModeValueInEC += 4;
				break;
			case ShiftType.ComfortMode:
				ShiftModeValueInEC = ShiftModeValueInEC;
				break;
			case ShiftType.GreenMode:
				ShiftModeValueInEC++;
				break;
			case ShiftType.ECO:
				ShiftModeValueInEC += 2;
				break;
			case ShiftType.User:
				ShiftModeValueInEC += 3;
				break;
			}
			break;
		}
		return ShiftModeValueInEC;
	}

	private void SetShiftModeValueInEC(int ShiftModeValueInEC)
	{
		int num = ShiftModeValueInEC;
		try
		{
			if (_isNewEC)
			{
				NativeNamedPipeClient.WMI2.Set_Data(210, new byte[1] { (byte)num });
				return;
			}
			int num2 = 7;
			string text = "System";
			string text2 = "root\\WMI:S:MSI_" + text + ":" + text + ":" + num2 + ":" + num;
			IntPtr intPtr = Marshal.StringToHGlobalAnsi(text2);
			IntPtr intPtr2 = Marshal.AllocHGlobal(360);
			bool flag = CallNamedPipe("\\\\.\\pipe\\simple", intPtr, (uint)(text2.Length + 1), intPtr2, 360u, out var lpBytesRead, 0u);
			int num3 = 0;
			while (!flag && num3 < 12)
			{
				Thread.Sleep(500);
				flag = CallNamedPipe("\\\\.\\pipe\\simple", intPtr, (uint)(text2.Length + 1), intPtr2, 360u, out lpBytesRead, 0u);
				num3++;
			}
			Marshal.FreeHGlobal(intPtr);
			Marshal.FreeHGlobal(intPtr2);
		}
		catch (Exception)
		{
		}
	}

	public void SwitchToNextShift()
	{
		switch (m_currentShiftType)
		{
		case ShiftType.SportMode:
			CurrentShiftType = ShiftType.ComfortMode;
			break;
		case ShiftType.ComfortMode:
			CurrentShiftType = ShiftType.GreenMode;
			break;
		case ShiftType.GreenMode:
			CurrentShiftType = ShiftType.SportMode;
			break;
		}
	}

	public void InitiateShiftMode(bool isS3 = false)
	{
		int shiftModeValueInEC = GetShiftModeValueInEC();
		if (m_bIsInitializing)
		{
		}
		shiftModeValueInEC &= 0xC3;
		IsHavingAbilityToSupportShiftMode = true;
		IsShiftModeActivated = true;
		m_bIsInitializing = false;
		shiftModeValueInEC = CalculateNewShiftModeValueInEC(shiftModeValueInEC, ShiftModeCalcType.Active);
		shiftModeValueInEC = CalculateNewShiftModeValueInEC(shiftModeValueInEC, ShiftModeCalcType.ChangeToCurrentShiftType, isS3);
		m_bIsInitializing = false;
	}

	protected void OnPropertyChanged(string propertyName)
	{
		OnPropertyChanged(new PropertyChangedEventArgs(propertyName));
	}

	protected virtual void OnPropertyChanged(PropertyChangedEventArgs e)
	{
		PropertyChanged?.Invoke(this, e);
	}

	public void ChangeShiftModeUI()
	{
		string subkey = "SOFTWARE\\Wow6432Node\\Dragon Center";
		RegistryKey localMachine = Registry.LocalMachine;
		RegistryKey registryKey = localMachine.CreateSubKey(subkey);
		try
		{
			if (m_currentShiftType == ShiftType.None)
			{
				registryKey.SetValue("Shift", "None", RegistryValueKind.String);
			}
			else
			{
				switch (m_currentShiftType)
				{
				case ShiftType.SportMode:
					registryKey.SetValue("Shift", "TurboMode", RegistryValueKind.String);
					break;
				case ShiftType.ComfortMode:
					registryKey.SetValue("Shift", "SportMode", RegistryValueKind.String);
					break;
				case ShiftType.GreenMode:
					registryKey.SetValue("Shift", "ComfortMode", RegistryValueKind.String);
					break;
				case ShiftType.User:
					registryKey.SetValue("Shift", "User", RegistryValueKind.String);
					break;
				case ShiftType.ECO:
					registryKey.SetValue("Shift", "ECO", RegistryValueKind.String);
					break;
				}
			}
		}
		catch (Exception)
		{
		}
		registryKey.Close();
	}
}
