using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Management;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Timers;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Forms;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shapes;
using API_Dynamic;
using Dragon_Center.Controls.TuneMgr.SetFunction;
using Feature_Manager.Properties;
using MSIWMIACPI2;
using MSI_NB_4Zone;
using MSI_NB_LedControl;
using Microsoft.Win32;
using NamedPipeClientLib;
using UC_Dynamic;

namespace Feature_Manager;

public partial class MainWindow : Window, INotifyPropertyChanged, IComponentConnector, IStyleConnector
{
	[Flags]
	public enum BatteryChargeStatus : byte
	{
		High = 1,
		Low = 2,
		Critical = 4,
		Charging = 8,
		NoSystemBattery = 0x80,
		Unknown = byte.MaxValue
	}

	public struct SYSTEM_POWER_STATUS
	{
		public byte ACLineStatus;

		public byte BatteryFlag;

		public byte BatteryLifePercent;

		public byte Reserved1;

		public int BatteryLifeTime;

		public int BatteryFullLifeTime;
	}

	private enum WMIEventCode
	{
		UserDefine = 111,
		DeviceKey = 70,
		BrightnessDown = 98,
		BrightnessUp = 99,
		OnlineBrocasting = 44,
		MediaPlayer = 23,
		ShiftingSpeed = 29,
		WMIEvent_ECO = 121,
		CoolerBoost = 4,
		Webcam = 87,
		Graphics_switch = 53,
		UserDefine2 = 127,
		MeetMode = 62,
		MonitorOff_New = 75,
		MonitorOff = 89,
		QuickCharge = 83,
		Microphone = 25,
		ScreenRotate = 57,
		Mystic = 102,
		WebCamLock = 15,
		Crosshair = 81
	}

	private static System.Timers.Timer aTimer;

	private static System.Timers.Timer aTimer_Crosshair;

	private ManagementEventWatcher WMIEventWatcher;

	private const int FanCPUT1Percentage = 11;

	private const int FanCPUT2Percentage = 12;

	private const int FanCPUT3Percentage = 13;

	private const int FanCPUT4Percentage = 14;

	private const int FanCPUT5Percentage = 15;

	private const int FanCPUT6Percentage = 16;

	private const int FanTemperature1 = 4;

	private const int FanTemperature2 = 5;

	private const int FanTemperature3 = 6;

	private const int FanTemperature4 = 7;

	private const int FanTemperature5 = 8;

	private const int FanTemperature6 = 9;

	private const int FanVGAT1Percentage = 11;

	private const int FanVGAT2Percentage = 12;

	private const int FanVGAT3Percentage = 13;

	private const int FanVGAT4Percentage = 14;

	private const int FanVGAT5Percentage = 15;

	private const int FanVGAT6Percentage = 16;

	private bool isFirstClickNotifyIcon = true;

	public const string __MAIN_WINDOW_TITLE__ = "Feature Manager";

	private NotifyIcon notifyIcon = new NotifyIcon();

	internal static Shift Shift_Data;

	private int Scenario_Index = 0;

	private int ModeIndex = 0;

	private readonly bool cliMode;

	private readonly ManualResetEventSlim applyFinished = new ManualResetEventSlim(false);

	private Exception applyError;

	private string BatteryCalibration_Path = AppDomain.CurrentDomain.SetupInformation.ApplicationBase + "BatteryCalibration.exe";

	private string KLM_Path = System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86), "Keyboard Lighting Manager\\Keyboard Lighting Manager.exe");

	private string KLM_Uninstall = System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86), "Keyboard Lighting Manager\\unins000.exe");

	private bool VGA_Type = false;

	public bool bool_Graphics_switch = false;

	private bool connection_result = false;

	private int LeavalSize = 0;

	private int currentGPU_Switch_Status = 0;

	private bool isSupport_New_GPU_Switch = false;

	private bool isSupport_UMA_Switch = false;

	private static string RegGeneral_Get = "HKEY_LOCAL_MACHINE\\SOFTWARE\\WOW6432Node\\MSI\\Feature Manager\\Component\\Base Module\\GeneralSetting";

	private bool isSupport_Discrete_Switch = false;

	private static bool isCoolerBoost = false;

	private Storyboard sb;

	private BackgroundWorker freeMemory_bw = new BackgroundWorker();

	private bool _isOn_SwitchFnWin;

	private bool isSupportGPU_OC = false;

	private int GPU_Clock = 0;

	private int GPU_Vram = 0;

	private int Current_Clock = 0;

	private int Current_Vram = 0;

	private int _cpuUsage = 0;

	private string freeMemory_string = "0";

	private Visibility ssd_ToolTip = Visibility.Collapsed;

	private Visibility hdd_ToolTip = Visibility.Collapsed;

	private double _CPU_arc_arge = 0.0;

	private double _GPU_arc_arge = 0.0;

	private int _gpuUsage;

	private int _diskLoading;

	private int _memoryUsage;

	private double memoryWith;

	private double diskLoadingWith;

	private int _batteryLifePercent;

	private string _powerPlanName = "N/A";

	private string _powerConsumption = "N/A";

	private string _cpuFanSpeed = "N/A";

	private string _gpuFanSpeed = "N/A";

	private string _gpuFanSpeed3 = "N/A";

	private string _gpuFanSpeed4 = "N/A";

	private int _cpuTemperature_int = 0;

	private int _gpuTemperature_int = 0;

	private string _cpuTemperature = "N/A";

	private string _gpuTemperature = "N/A";

	private string _gpuCore = "N/A";

	private string _gpuVRAM = "N/A";

	private string _ethernetTraffic;

	private string _wifiTraffic;

	private string _cpuClock = "N/A";

	private string _cpuVClock = "N/A";

	private string cpu_Name = "";

	private string gpu_Name = "";

	private Visibility isGPU_Nvidai = Visibility.Visible;

	private int iTotalMemoryInMB;

	private List<Disk_Info> userDisk_info;

	public PerformanceMonitor _perfMon;

	private static string _oldGPU_OC_Value;

	private static string _oldGPU_Memory_Value;

	private bool Running = false;

	private bool fagLoad = false;

	private Thread Thread_Timer = null;

	private bool isfisr = true;

	private IntPtr hSLEEPRESUME;

	private const int WM_POWERBROADCAST = 536;

	private const int PBT_APMPOWERSTATUSCHANGE__ = 10;

	private const int PBT_APMSUSPEND = 4;

	private const int PBT_APMRESUMESUSPEND = 7;

	private const int PBT_POWERSETTINGCHANGE__ = 32787;

	private const int PBT_APMRESUMEAUTOMATIC = 18;

	private const int DEVICE_NOTIFY_WINDOW_HANDLE = 0;

	private bool isRsetCrosshaire = false;

	public bool IsSupport_UMA_Switch
	{
		get
		{
			return isSupport_UMA_Switch;
		}
		set
		{
			isSupport_UMA_Switch = value;
			OnPropertyChanged("IsSupport_UMA_Switch");
		}
	}

	public bool IsSupport_Discrete_Switch
	{
		get
		{
			return isSupport_Discrete_Switch;
		}
		set
		{
			isSupport_Discrete_Switch = value;
			OnPropertyChanged("IsSupport_Discrete_Switch");
		}
	}

	public static bool IsCoolerBoost
	{
		get
		{
			int num = 0;
			if (App.isNewEC)
			{
				bool readSuccess = false;
				byte[] array = NativeNamedPipeClient.WMI2.Get_Data(152, out readSuccess);
				if (readSuccess)
				{
					return array[0].GetBit(7);
				}
			}
			return false;
		}
		set
		{
			isCoolerBoost = value;
			if (App.isNewEC)
			{
				bool readSuccess = false;
				byte[] array = NativeNamedPipeClient.WMI2.Get_Data(152, out readSuccess);
				if (readSuccess)
				{
					array[0] = array[0].SetBit(7, isCoolerBoost);
					NativeNamedPipeClient.WMI2.Set_Data(152, array);
				}
			}
		}
	}

	public bool IsOn_SwitchFnWin
	{
		get
		{
			return _isOn_SwitchFnWin;
		}
		set
		{
			_isOn_SwitchFnWin = value;
			OnPropertyChanged("IsOn_SwitchFnWin");
		}
	}

	public int CpuUsage
	{
		get
		{
			return _cpuUsage;
		}
		set
		{
			_cpuUsage = value;
			CPU_arc_arge = value;
			OnPropertyChanged("CpuUsage");
		}
	}

	public string FreeMemory_string
	{
		get
		{
			return freeMemory_string;
		}
		set
		{
			freeMemory_string = value;
			OnPropertyChanged("FreeMemory_string");
		}
	}

	public Visibility SSD_ToolTip
	{
		get
		{
			return ssd_ToolTip;
		}
		set
		{
			ssd_ToolTip = value;
			OnPropertyChanged("SSD_ToolTip");
		}
	}

	public Visibility HDD_ToolTip
	{
		get
		{
			return hdd_ToolTip;
		}
		set
		{
			hdd_ToolTip = value;
			OnPropertyChanged("HDD_ToolTip");
		}
	}

	public double CPU_arc_arge
	{
		get
		{
			return _CPU_arc_arge;
		}
		set
		{
			_CPU_arc_arge = value * 3.6;
			OnPropertyChanged("CPU_arc_arge");
		}
	}

	public double GPU_arc_arge
	{
		get
		{
			return _GPU_arc_arge;
		}
		set
		{
			_GPU_arc_arge = value;
			OnPropertyChanged("GPU_arc_arge");
		}
	}

	public int GpuUsage
	{
		get
		{
			return _gpuUsage;
		}
		set
		{
			_gpuUsage = value;
			GPU_arc_arge = (double)value * 3.6;
			OnPropertyChanged("GpuUsage");
		}
	}

	public int DiskLoading
	{
		get
		{
			return _diskLoading;
		}
		set
		{
			_diskLoading = value;
			DiskLoadingWith = 1.12 * (double)value;
			OnPropertyChanged("DiskLoading");
		}
	}

	public int MemoryUsage
	{
		get
		{
			return _memoryUsage;
		}
		set
		{
			_memoryUsage = value;
			MemoryWith = 1.12 * (double)value;
			OnPropertyChanged("MemoryUsage");
		}
	}

	public double MemoryWith
	{
		get
		{
			return memoryWith;
		}
		set
		{
			memoryWith = value;
			OnPropertyChanged("MemoryWith");
		}
	}

	public double DiskLoadingWith
	{
		get
		{
			return diskLoadingWith;
		}
		set
		{
			diskLoadingWith = value;
			OnPropertyChanged("DiskLoadingWith");
		}
	}

	public int BatteryLifePercent
	{
		get
		{
			return _batteryLifePercent;
		}
		set
		{
			_batteryLifePercent = value;
			OnPropertyChanged("BatteryLifePercent");
		}
	}

	public string PowerPlanName
	{
		get
		{
			return _powerPlanName;
		}
		set
		{
			_powerPlanName = value;
			OnPropertyChanged("PowerPlanName");
		}
	}

	public string PowerConsumption
	{
		get
		{
			return _powerConsumption;
		}
		set
		{
			_powerConsumption = value;
			OnPropertyChanged("PowerConsumption");
		}
	}

	public string CpuFanSpeed
	{
		get
		{
			return _cpuFanSpeed;
		}
		set
		{
			_cpuFanSpeed = value;
			OnPropertyChanged("CpuFanSpeed");
		}
	}

	public string GpuFanSpeed
	{
		get
		{
			return _gpuFanSpeed;
		}
		set
		{
			_gpuFanSpeed = value;
			OnPropertyChanged("GpuFanSpeed");
		}
	}

	public string FanFanSpeed3
	{
		get
		{
			return _gpuFanSpeed3;
		}
		set
		{
			_gpuFanSpeed3 = value;
			OnPropertyChanged("FanFanSpeed3");
		}
	}

	public string FanFanSpeed4
	{
		get
		{
			return _gpuFanSpeed4;
		}
		set
		{
			_gpuFanSpeed4 = value;
			OnPropertyChanged("FanFanSpeed4");
		}
	}

	public int CpuTemperature_int
	{
		get
		{
			return _cpuTemperature_int;
		}
		set
		{
			_cpuTemperature_int = value;
			OnPropertyChanged("CpuTemperature_int");
		}
	}

	public int GpuTemperature_int
	{
		get
		{
			return _gpuTemperature_int;
		}
		set
		{
			_gpuTemperature_int = value;
			OnPropertyChanged("GpuTemperature_int");
		}
	}

	public string CpuTemperature
	{
		get
		{
			return _cpuTemperature;
		}
		set
		{
			_cpuTemperature = value;
			OnPropertyChanged("CpuTemperature");
		}
	}

	public string GpuTemperature
	{
		get
		{
			return _gpuTemperature;
		}
		set
		{
			_gpuTemperature = value;
			OnPropertyChanged("GpuTemperature");
		}
	}

	public string GpuCore
	{
		get
		{
			return _gpuCore;
		}
		set
		{
			_gpuCore = value;
			OnPropertyChanged("GpuCore");
		}
	}

	public string GpuVRAM
	{
		get
		{
			return _gpuVRAM;
		}
		set
		{
			_gpuVRAM = value;
			OnPropertyChanged("GpuVRAM");
		}
	}

	public string EthernetTraffic
	{
		get
		{
			return _ethernetTraffic;
		}
		set
		{
			_ethernetTraffic = value;
			OnPropertyChanged("EthernetTraffic");
		}
	}

	public string WifiTraffic
	{
		get
		{
			return _wifiTraffic;
		}
		set
		{
			_wifiTraffic = value;
			OnPropertyChanged("WifiTraffic");
		}
	}

	public string CpuClock
	{
		get
		{
			return _cpuClock;
		}
		set
		{
			_cpuClock = value;
			OnPropertyChanged("CpuClock");
		}
	}

	public string CpuVClock
	{
		get
		{
			return _cpuVClock;
		}
		set
		{
			_cpuVClock = value;
			OnPropertyChanged("CpuVClock");
		}
	}

	public string CPU_Name
	{
		get
		{
			return cpu_Name;
		}
		set
		{
			cpu_Name = value;
			OnPropertyChanged("CPU_Name");
		}
	}

	public string GPU_Name
	{
		get
		{
			return gpu_Name;
		}
		set
		{
			gpu_Name = value;
			OnPropertyChanged("GPU_Name");
		}
	}

	public Visibility IsGPU_Nvidai
	{
		get
		{
			return isGPU_Nvidai;
		}
		set
		{
			isGPU_Nvidai = value;
			OnPropertyChanged("IsGPU_Nvidai");
		}
	}

	public int ITotalMemoryInMB
	{
		get
		{
			return iTotalMemoryInMB;
		}
		set
		{
			iTotalMemoryInMB = value;
			OnPropertyChanged("ITotalMemoryInMB");
		}
	}

	public List<Disk_Info> UserDiskInfoList
	{
		get
		{
			return userDisk_info;
		}
		set
		{
			userDisk_info = value;
			OnPropertyChanged("UserDiskInfoList");
		}
	}

	private static string oldGPU_OC_Value
	{
		get
		{
			return _oldGPU_OC_Value;
		}
		set
		{
			_oldGPU_OC_Value = value;
		}
	}

	private static string oldGPU_Memory_Value
	{
		get
		{
			return _oldGPU_Memory_Value;
		}
		set
		{
			_oldGPU_Memory_Value = value;
		}
	}

	public event PropertyChangedEventHandler PropertyChanged = delegate
	{
	};

	protected virtual void OnPropertyChanged(string prop)
	{
		PropertyChanged(this, new PropertyChangedEventArgs(prop));
	}

	[DllImport("kernel32")]
	private static extern void GetSystemPowerStatus(ref SYSTEM_POWER_STATUS lpSystemPowerStatus);

	[DllImport("psapi")]
	public static extern int EmptyWorkingSet(IntPtr handle);

	public MainWindow() : this(false)
	{
	}

	internal MainWindow(bool cliMode)
	{
		this.cliMode = cliMode;
		if (cliMode)
		{
			InitializeCliMode();
			return;
		}
		bool flag = NativeNamedPipeClient.ConnectNamedPipeServer(IntPtr.Zero);
		int num = 0;
		while (!flag)
		{
			num++;
			SpinWait.SpinUntil(() => false, 1000);
			if (num == 10)
			{
				Close();
				return;
			}
			flag = NativeNamedPipeClient.ConnectNamedPipeServer(IntPtr.Zero);
		}
		ContentRendered += MainWindow_ContentRendered;
		bool flag2 = NativeNamedPipeClient.WriteRegistry(NativeNamedPipeClient.RegistryRoot.LocalMachine, "SOFTWARE\\WOW6432Node\\MSI\\Feature Manager\\Component\\Base Module\\User Scenario", "CenterRun", "1");
		if (App.HookName == "FW_CH")
		{
			try
			{
				NativeNamedPipeClient.WriteRegistry(NativeNamedPipeClient.RegistryRoot.LocalMachine, App.__TEMP_FOLDER_PATH_Service_, "FW_CH", "0");
				WqlEventQuery query = new WqlEventQuery("SELECT * FROM RegistryValueChangeEvent WHERE Hive = 'HKEY_LOCAL_MACHINE'AND KeyPath = 'SOFTWARE\\\\Wow6432Node\\\\MSI\\\\Feature Manager\\\\Component\\\\Base Module\\\\User Scenario' AND ValueName='FW_CH'");
				ManagementEventWatcher managementEventWatcher = new ManagementEventWatcher(query);
				managementEventWatcher.EventArrived += WatcherACAIntelligentCH_EventArrived;
				managementEventWatcher.Start();
			}
			catch
			{
			}
		}
		else
		{
			try
			{
				NativeNamedPipeClient.WriteRegistry(NativeNamedPipeClient.RegistryRoot.LocalMachine, App.__TEMP_FOLDER_PATH_Service_, App.HookName, "0");
				WqlEventQuery query2 = new WqlEventQuery("SELECT * FROM RegistryValueChangeEvent WHERE Hive = 'HKEY_LOCAL_MACHINE'AND KeyPath = 'SOFTWARE\\\\Wow6432Node\\\\MSI\\\\Feature Manager\\\\Component\\\\Base Module\\\\User Scenario' AND ValueName='" + App.HookName + "'");
				ManagementEventWatcher managementEventWatcher2 = new ManagementEventWatcher(query2);
				managementEventWatcher2.EventArrived += WatcherACAIntelligentCH_EventArrived;
				managementEventWatcher2.Start();
			}
			catch
			{
			}
			try
			{
				NativeNamedPipeClient.WriteRegistry(NativeNamedPipeClient.RegistryRoot.LocalMachine, App.__TEMP_FOLDER_PATH_Service_, "FW_CH", "0");
				WqlEventQuery query3 = new WqlEventQuery("SELECT * FROM RegistryValueChangeEvent WHERE Hive = 'HKEY_LOCAL_MACHINE'AND KeyPath = 'SOFTWARE\\\\Wow6432Node\\\\MSI\\\\Feature Manager\\\\Component\\\\Base Module\\\\User Scenario' AND ValueName='FW_CH'");
				ManagementEventWatcher managementEventWatcher3 = new ManagementEventWatcher(query3);
				managementEventWatcher3.EventArrived += WatcherACAIntelligentFWCH_EventArrived;
				managementEventWatcher3.Start();
			}
			catch
			{
			}
		}
		StateChanged += MainWindow_StateChanged;
		NativeNamedPipeClient.WriteRegistry(NativeNamedPipeClient.RegistryRoot.LocalMachine, App.__TEMP_FOLDER_PATH_Service_, App.HookName, "0");
		NativeNamedPipeClient.WriteRegistry(NativeNamedPipeClient.RegistryRoot.LocalMachine, "SOFTWARE\\WOW6432Node\\MSI\\Feature Manager\\NB", "UserScenario_Count", "4");
		NativeNamedPipeClient.WriteRegistry(NativeNamedPipeClient.RegistryRoot.LocalMachine, "SOFTWARE\\WOW6432Node\\MSI\\Feature Manager\\NB", "IsADL", "0");
		int num2 = 5;
		try
		{
			num2 = int.Parse(Registry.GetValue("HKEY_LOCAL_MACHINE\\SOFTWARE\\WOW6432Node\\MSI\\Feature Manager\\Component\\Base Module\\User Scenario", "CrosshairMove", "5").ToString(), CultureInfo.InvariantCulture);
		}
		catch
		{
			num2 = 5;
		}
		if (num2 == 5)
		{
			try
			{
				bool flag3 = NativeNamedPipeClient.WriteRegistry(NativeNamedPipeClient.RegistryRoot.LocalMachine, "SOFTWARE\\WOW6432Node\\MSI\\Feature Manager\\Component\\Base Module\\User Scenario", "CrosshairMove", "1");
			}
			catch
			{
			}
			num2 = 0;
		}
		int num3 = 1;
		try
		{
			num3 = int.Parse(Registry.GetValue("HKEY_LOCAL_MACHINE\\SOFTWARE\\WOW6432Node\\MSI\\Feature Manager\\Component\\Base Module\\User Scenario", "Mode", "1").ToString(), CultureInfo.InvariantCulture);
		}
		catch
		{
			num3 = 1;
		}
		try
		{
			WqlEventQuery query4 = new WqlEventQuery("SELECT * FROM RegistryValueChangeEvent WHERE Hive = 'HKEY_LOCAL_MACHINE'AND KeyPath = 'SOFTWARE\\\\Wow6432Node\\\\MSI\\\\Feature Manager\\\\Component\\\\Base Module\\\\User Scenario' AND ValueName='Mode'");
			ManagementEventWatcher managementEventWatcher4 = new ManagementEventWatcher(query4);
			managementEventWatcher4.EventArrived += WatcherACAIntelligentMode_EventArrived;
			managementEventWatcher4.Start();
		}
		catch
		{
		}
		Check_Fan();
		InitializeComponent();
		CPU_Name = GetCPUNameFromRegistry();
		try
		{
			_perfMon = new PerformanceMonitor();
			if (!CPU_Name.Contains("Intel"))
			{
				_perfMon.isIntel = false;
			}
			_perfMon.DoInit();
			_perfMon.isInit = true;
			Check_GPU();
		}
		catch (Exception)
		{
		}
		IsVisibleChanged += MainWindow_IsVisibleChanged;
		C_Localization.ChangeToSelectedLanguage(C_Localization.GetCurrentUILanguageResourceName(), this);
		SYSTEM_POWER_STATUS lpSystemPowerStatus = default;
		GetSystemPowerStatus(ref lpSystemPowerStatus);
		if (lpSystemPowerStatus.BatteryFlag == 128)
		{
			uxBatteryBtn.IsEnabled = false;
		}
		switch (num3.ToString())
		{
		case "1":
			ModeIndex = 0;
			Scenario_Index = 0;
			break;
		case "2":
			ModeIndex = 1;
			uxBalancedRB.IsChecked = true;
			Scenario_Index = 2;
			break;
		case "3":
			ModeIndex = 2;
			uxSilentRB.IsChecked = true;
			Scenario_Index = 2;
			break;
		case "4":
			ModeIndex = 3;
			uxBatteryRB.IsChecked = true;
			Scenario_Index = 3;
			break;
		}
		if (!cliMode)
		{
		ThreadStart start = () =>
		{
			try
			{
				WqlEventQuery query5 = new WqlEventQuery("SELECT * FROM MSI_Event");
				ManagementScope managementScope = new ManagementScope("\\\\.\\root\\WMI");
				managementScope.Connect();
				if (managementScope.IsConnected)
				{
					WMIEventWatcher = new ManagementEventWatcher(managementScope, query5);
					WMIEventWatcher.EventArrived += WMIEventWatcher_EventArrived;
					WMIEventWatcher.Start();
				}
			}
			catch (Exception)
			{
			}
		};
		new Thread(start).Start();
		}
		aTimer = new System.Timers.Timer(1000.0);
		aTimer.Elapsed += ATimer_Elapsed;
		aTimer.AutoReset = false;
		aTimer.Enabled = !cliMode;
		aTimer_Crosshair = new System.Timers.Timer(1500.0);
		aTimer_Crosshair.Elapsed += ATimer_Crosshair_Elapsed;
		aTimer_Crosshair.AutoReset = false;
		Process[] processesByName = Process.GetProcessesByName("MSI_Crosshair");
		if (processesByName.Length != 0)
		{
			uxCDcb.IsChecked = true;
		}
		freeMemory_bw.WorkerSupportsCancellation = true;
		freeMemory_bw.DoWork += freeMemory_bw_DoWork;
		freeMemory_bw.RunWorkerCompleted += FreeMemory_bw_RunWorkerCompleted;
		sb = FindResource("Storyboard1") as Storyboard;
		WindowState = WindowState.Normal;
		Visibility = Visibility.Visible;
		Width = 1.0;
		Height = 1.0;
		Visibility = Visibility.Hidden;
		Hide();
		uint num4 = 0u;
		if (App.isNewEC)
		{
			bool readSuccess = false;
			byte[] array = NativeNamedPipeClient.WMI2.Get_Data(47, out readSuccess);
			if (readSuccess)
			{
				num4 = array[0];
			}
		}
		else
		{
			bool success = false;
			num4 = WinAndFnChange.MSI_App_Service_ReadMemoryEC(4227860527uL, out success);
		}
		if (File.Exists(KLM_Path))
		{
			bool flag4 = NativeNamedPipeClient.WriteRegistry(NativeNamedPipeClient.RegistryRoot.LocalMachine, "SOFTWARE\\WOW6432Node\\MSI\\Feature Manager\\Component\\Base Module\\User Scenario", "KLM", "0");
			string fileName = System.Windows.Forms.Application.StartupPath + "\\CheckKLM.exe";
			int processID = -1;
			bool runSuccess = false;
			string text = NativeNamedPipeClient.RunExecutableByService(new ProcessStartInfo
			{
				FileName = fileName,
				Arguments = "21"
			}, out processID, out runSuccess);
			Thread.Sleep(2000);
			string empty = string.Empty;
			try
			{
				empty = Registry.GetValue("HKEY_LOCAL_MACHINE\\SOFTWARE\\WOW6432Node\\MSI\\Feature Manager\\Component\\Base Module\\User Scenario", "KLM", "").ToString();
			}
			catch
			{
				empty = "";
			}
			if (empty == "1")
			{
				connection_result = true;
			}
		}
		LeavalSize++;
		if ((num4 & 0x40) == 64)
		{
			LeavalSize++;
			if (!File.Exists(KLM_Path))
			{
				uxKLMBtn.Visibility = Visibility.Collapsed;
			}
			else
			{
				LeavalSize++;
			}
			int num5 = int.Parse(Registry.GetValue("HKEY_LOCAL_MACHINE\\SOFTWARE\\WOW6432Node\\MSI\\Feature Manager\\Component\\Base Module\\User Scenario", "FW_SupportNewGPU", "2").ToString(), CultureInfo.InvariantCulture);
			int num6 = 0;
			while (num5 == 2)
			{
				num6++;
				SpinWait.SpinUntil(() => false, 1000);
				if (num6 == 10)
				{
					num5 = 0;
					break;
				}
				num5 = int.Parse(Registry.GetValue("HKEY_LOCAL_MACHINE\\SOFTWARE\\WOW6432Node\\MSI\\Feature Manager\\Component\\Base Module\\User Scenario", "FW_SupportNewGPU", "2").ToString(), CultureInfo.InvariantCulture);
			}
			if (num5 == 1)
			{
				isSupport_New_GPU_Switch = true;
				currentGPU_Switch_Status = int.Parse(Registry.GetValue("HKEY_LOCAL_MACHINE\\SOFTWARE\\WOW6432Node\\MSI\\Feature Manager\\Component\\Base Module\\User Scenario", "FW_CurrentNewGPU", "0").ToString(), CultureInfo.InvariantCulture);
				int num7 = int.Parse(Registry.GetValue("HKEY_LOCAL_MACHINE\\SOFTWARE\\WOW6432Node\\MSI\\Feature Manager\\Component\\Base Module\\User Scenario", "FW_SupportUMA", "0").ToString(), CultureInfo.InvariantCulture);
				if (num7 == 1)
				{
					IsSupport_UMA_Switch = true;
				}
				else
				{
					IsSupport_UMA_Switch = false;
				}
				if (isSupport_UMA_Switch)
				{
					uxIntegratedMode.Visibility = Visibility.Visible;
				}
				int num8 = int.Parse(Registry.GetValue("HKEY_LOCAL_MACHINE\\SOFTWARE\\WOW6432Node\\MSI\\Feature Manager\\Component\\Base Module\\User Scenario", "FW_SupportDiscrete", "0").ToString(), CultureInfo.InvariantCulture);
				if (num8 == 1)
				{
					IsSupport_Discrete_Switch = true;
				}
				else
				{
					IsSupport_Discrete_Switch = false;
				}
				if (IsSupport_Discrete_Switch)
				{
					uxDiscreteMode.Visibility = Visibility.Visible;
				}
			}
			else
			{
				IsSupport_Discrete_Switch = true;
				uxDiscreteMode.Visibility = Visibility.Visible;
			}
		}
		else
		{
			if (!File.Exists(KLM_Path))
			{
				uxKLMBtn.Visibility = Visibility.Collapsed;
			}
			else
			{
				LeavalSize++;
			}
			uxGPUGrid.Visibility = Visibility.Collapsed;
		}
		if (uxGPUGrid.Visibility == Visibility.Visible)
		{
			if (isSupport_New_GPU_Switch)
			{
				setGPU_Switch(currentGPU_Switch_Status);
			}
			else
			{
				if (App.isNewEC)
				{
					bool readSuccess2 = false;
					byte[] array2 = NativeNamedPipeClient.WMI2.Get_Data(46, out readSuccess2);
					if (readSuccess2)
					{
						if (array2[0].GetBit(6))
						{
							VGA_Type = true;
						}
						else
						{
							VGA_Type = false;
						}
					}
				}
				else if ((SCM.LoadWMIValue("MSI_Device", 0) & 0x40) == 64)
				{
					VGA_Type = true;
				}
				else
				{
					VGA_Type = false;
				}
				if (!VGA_Type)
				{
					cboBox_GraphicsSwithc.SelectedIndex = 0;
				}
				else
				{
					cboBox_GraphicsSwithc.SelectedIndex = 1;
				}
			}
			cboBox_GraphicsSwithc.SelectionChanged += CboBox_GraphicsSwithc_SelectionChanged;
		}
		bool readSuccess3 = false;
		byte[] array3 = NativeNamedPipeClient.WMI2.Get_Data(215, out readSuccess3);
		if (readSuccess3 && array3[0].GetBit(7))
		{
			uxBatteryMasterGrid.Visibility = Visibility.Visible;
			int result = 100;
			if (!int.TryParse(getGeneralReg("BatterMasterST"), out result))
			{
				result = 100;
			}
			switch (result)
			{
			case 100:
				cboBox_BM.SelectedIndex = 2;
				break;
			case 80:
				cboBox_BM.SelectedIndex = 1;
				break;
			case 60:
				cboBox_BM.SelectedIndex = 0;
				break;
			}
			cboBox_BM.SelectionChanged += CboBox_BM_SelectionChanged;
		}
		int num9 = int.Parse(Registry.GetValue("HKEY_LOCAL_MACHINE\\SOFTWARE\\WOW6432Node\\MSI\\Feature Manager\\Component\\Base Module\\User Scenario", "FW_WinFn", "0").ToString(), CultureInfo.InvariantCulture);
		if (num9 > 0)
		{
			uxSwtichCB.IsChecked = true;
		}
		else
		{
			uxSwtichCB.IsChecked = false;
		}
		num9 = int.Parse(Registry.GetValue("HKEY_LOCAL_MACHINE\\SOFTWARE\\WOW6432Node\\MSI\\Feature Manager\\Component\\Base Module\\User Scenario", "FW_WinKey", "1").ToString(), CultureInfo.InvariantCulture);
		if (num9 > 0)
		{
			uxWinKeyCB.IsChecked = true;
		}
		else
		{
			uxWinKeyCB.IsChecked = false;
		}
		aTimer.Stop();
		if (!cliMode)
		{
			aTimer.Start();
		}
	}

	private void CboBox_BM_SelectionChanged(object sender, SelectionChangedEventArgs e)
	{
		bool flag = NativeNamedPipeClient.ConnectNamedPipeServer(IntPtr.Zero);
		string sNewValue = "100";
		switch (cboBox_BM.SelectedIndex)
		{
		case 0:
			sNewValue = "60";
			break;
		case 1:
			sNewValue = "80";
			break;
		}
		bool flag2 = NativeNamedPipeClient.WriteRegistry(NativeNamedPipeClient.RegistryRoot.LocalMachine, "SOFTWARE\\WOW6432Node\\MSI\\Feature Manager\\Component\\Base Module\\GeneralSetting", "BatterMasterST", sNewValue);
		SetBatteryMaster(cboBox_BM.SelectedIndex);
	}

	private void ATimer_Crosshair_Elapsed(object sender, ElapsedEventArgs e)
	{
		System.Windows.Application.Current.Dispatcher.Invoke(() =>
		{
			if (uxCDcb.IsChecked == true)
			{
				int processID = -1;
				bool runSuccess = false;
				string fileName = System.Windows.Forms.Application.StartupPath + "\\MSI_Crosshair.exe";
				string text = NativeNamedPipeClient.RunExecutableByService(new ProcessStartInfo
				{
					FileName = fileName,
					Arguments = "/disable"
				}, out processID, out runSuccess);
			}
			else
			{
				bool flag = NativeNamedPipeClient.ConnectNamedPipeServer(IntPtr.Zero);
				bool flag2 = NativeNamedPipeClient.WriteRegistry(NativeNamedPipeClient.RegistryRoot.LocalMachine, "SOFTWARE\\WOW6432Node\\MSI\\Feature Manager\\Component\\Base Module\\User Scenario", "CrosshairChange", "6");
				SpinWait.SpinUntil(() => false, 1000);
				Process[] processesByName = Process.GetProcessesByName("MSI_Crosshair");
				foreach (Process process in processesByName)
				{
					process.Kill();
				}
			}
		});
	}

	public static string GetCPUNameFromRegistry()
	{
		RegistryKey registryKey = Registry.LocalMachine.OpenSubKey("HARDWARE\\DESCRIPTION\\System\\CentralProcessor\\0");
		string result = null;
		if (registryKey != null)
		{
			result = registryKey.GetValue("ProcessorNameString")?.ToString();
		}
		registryKey.Close();
		return result;
	}

	private void Process_Timer()
	{
		while (Running && Running)
		{
			_perfMon.UpdateAll();
			try
			{
				if (_perfMon != null)
				{
					CpuUsage = _perfMon.CpuUsage;
					GpuUsage = _perfMon.GpuUsage;
					DiskLoading = _perfMon.DiskLoading;
					MemoryUsage = _perfMon.MemoryUsage;
					BatteryLifePercent = _perfMon.BatteryLifePercent;
					PowerPlanName = _perfMon.PowerPlanName;
					PowerConsumption = _perfMon.PowerConsumption;
					CpuFanSpeed = _perfMon.CpuFanSpeed;
					GpuFanSpeed = _perfMon.GpuFanSpeed;
					CpuTemperature_int = _perfMon.CpuTemperature_int;
					GpuTemperature_int = _perfMon.GpuTemperature_int;
					if (_perfMon.CpuTemperature == "N/A")
					{
						CpuTemperature = _perfMon.CpuTemperature;
					}
					else
					{
						CpuTemperature = _perfMon.CpuTemperature;
					}
					if (_perfMon.GpuTemperature == "N/A")
					{
						GpuTemperature = _perfMon.GpuTemperature;
					}
					else
					{
						GpuTemperature = _perfMon.GpuTemperature;
					}
					if (_perfMon.GPU_Core == "N/A")
					{
						GpuCore = _perfMon.GPU_Core;
						GpuVRAM = _perfMon.GPU_VRAM;
					}
					else
					{
						GpuCore = _perfMon.GPU_Core + " MHz";
						GpuVRAM = _perfMon.GPU_VRAM + " MHz";
					}
					try
					{
						if (_perfMon.EthernetTraffic > 1048576)
						{
							EthernetTraffic = (_perfMon.EthernetTraffic / 1048576).ToString("0.00") + " MB/s";
						}
						else if (_perfMon.EthernetTraffic > 1024)
						{
							EthernetTraffic = (_perfMon.EthernetTraffic / 1024).ToString("0.00") + " KB/s";
						}
						else
						{
							EthernetTraffic = _perfMon.EthernetTraffic + " Bytes/s";
						}
					}
					catch (Exception)
					{
					}
					try
					{
						if (_perfMon.WifiTraffic > 1048576)
						{
							WifiTraffic = (_perfMon.WifiTraffic / 1048576).ToString("0.00") + " MB/s";
						}
						else if (_perfMon.WifiTraffic > 1024)
						{
							WifiTraffic = (_perfMon.WifiTraffic / 1024).ToString("0.00") + " KB/s";
						}
						else
						{
							WifiTraffic = _perfMon.WifiTraffic + " Bytes/s";
						}
					}
					catch (Exception)
					{
					}
					CpuClock = _perfMon.CpuClock;
					CpuVClock = _perfMon.CpuVClock;
					GPU_Name = _perfMon.Nv_Card_Name;
					ITotalMemoryInMB = _perfMon.TotalMemoryInMB;
					if (!fagLoad)
					{
						fagLoad = true;
						if (!GPU_Name.ToLowerInvariant().Contains("nvidia"))
						{
							IsGPU_Nvidai = Visibility.Collapsed;
						}
						UserDiskInfoList = _perfMon.UserDisk_info;
						Dispatcher.BeginInvoke((Action)(() =>
						{
							int num = 0;
							int num2 = 0;
							double num3 = 0.0;
							double num4 = 0.0;
							double num5 = 0.0;
							double num6 = 0.0;
							bool flag = false;
							bool flag2 = false;
							int num7 = 0;
							int num8 = 0;
							foreach (Disk_Info userDiskInfo in UserDiskInfoList)
							{
								if (userDiskInfo.IsSSD)
								{
									Rectangle rectangle = uxSSDwp.Children[num] as Rectangle;
									rectangle.Visibility = Visibility.Visible;
									num3 += userDiskInfo.DiskSize;
									num5 += userDiskInfo.Available;
									num++;
									if (userDiskInfo.Warn)
									{
										flag = true;
									}
								}
								else
								{
									Rectangle rectangle2 = uxHDDwp.Children[num2] as Rectangle;
									rectangle2.Visibility = Visibility.Visible;
									num4 += userDiskInfo.DiskSize;
									num6 += userDiskInfo.Available;
									num2++;
									if (userDiskInfo.Warn)
									{
										flag2 = true;
									}
								}
							}
							if (num == 0)
							{
								uxSSDGrid.Visibility = Visibility.Collapsed;
							}
							else
							{
								if (num5 == 0.0)
								{
									uxSSDValueTB.Text = "0 %";
								}
								else
								{
									num7 = (int)(100.0 - Math.Round(num5 * 100.0 / num3, 1));
									uxSSDValueTB.Text = num7 + " %";
								}
								uxSSDTotalValue.Text = num5.ToString();
								uxSSDrect.Width = (double)num7 * 0.6;
								if (num7 > 75)
								{
									SolidColorBrush solidColorBrush = new SolidColorBrush
									{
										Color = Color.FromArgb(byte.MaxValue, 235, 44, 67)
									};
									uxSSDTotalValue.Foreground = solidColorBrush;
									uxSSDrect.Fill = solidColorBrush;
								}
							}
							if (num2 == 0)
							{
								uxHDDGrid.Visibility = Visibility.Collapsed;
							}
							else
							{
								if (num6 == 0.0)
								{
									uxHDDValueTB.Text = "0 %";
								}
								else
								{
									num8 = (int)(100.0 - Math.Round(num6 * 100.0 / num4, 1));
									uxHDDValueTB.Text = num8 + " %";
								}
								uxHddTotalValue.Text = num6.ToString();
								uxHDDrect.Width = (double)num8 * 0.6;
								if (num8 > 75)
								{
									SolidColorBrush solidColorBrush = new SolidColorBrush
									{
										Color = Color.FromArgb(byte.MaxValue, 235, 44, 67)
									};
									uxHddTotalValue.Foreground = solidColorBrush;
									uxHDDrect.Fill = solidColorBrush;
								}
								else
								{
									SolidColorBrush solidColorBrush = new SolidColorBrush();
								}
							}
							bool flag3 = false;
							foreach (Grid child in uxContentSP.Children)
							{
								if (child.Visibility == Visibility.Visible)
								{
									flag3 = !flag3;
									if (!flag3 && child.Children[0] is Rectangle)
									{
										Rectangle rectangle3 = child.Children[0] as Rectangle;
										rectangle3.Visibility = Visibility.Hidden;
									}
								}
							}
						}));
					}
				}
			}
			catch (Exception ex3)
			{
				Console.WriteLine("JSONDeSerializer failed: " + ex3.Message);
			}
			try
			{
				Thread.Sleep(1000);
			}
			catch (ThreadInterruptedException)
			{
			}
			catch (ThreadAbortException)
			{
			}
			finally
			{
				Console.WriteLine("Thread '{0}' executing finally block.", Thread.CurrentThread.Name);
			}
		}
	}

	private void MainWindow_StateChanged(object sender, EventArgs e)
	{
		int num = 0;
	}

	private void MainWindow_IsVisibleChanged(object sender, DependencyPropertyChangedEventArgs e)
	{
		if (IsVisible)
		{
			Running = true;
			Thread_Timer = new Thread(Process_Timer);
			Thread_Timer.Start();
			return;
		}
		Running = false;
		if (Thread_Timer != null)
		{
			Thread_Timer.Interrupt();
			Thread_Timer = null;
		}
	}

	private void WatcherACAIntelligentFWCH_EventArrived(object sender, EventArrivedEventArgs e)
	{
		object value = Registry.GetValue(App.__TEMP_FOLDER_PATH__, "FW_CH", "0");
		if (value.ToString() == "1")
		{
			try
			{
				System.Windows.Application.Current.Dispatcher.Invoke(() =>
				{
					notifyIcon_DoubleClick(null, null);
				});
			}
			catch (Exception)
			{
			}
		}
		else if (value.ToString() == "2")
		{
			ResumeAutomatic();
		}
		NativeNamedPipeClient.WriteRegistry(NativeNamedPipeClient.RegistryRoot.LocalMachine, App.__TEMP_FOLDER_PATH_Service_, "FW_CH", "0");
	}

	private void WatcherACAIntelligentMode_EventArrived(object sender, EventArrivedEventArgs e)
	{
		int value = 1;
		try
		{
			value = int.Parse(Registry.GetValue("HKEY_LOCAL_MACHINE\\SOFTWARE\\WOW6432Node\\MSI\\Feature Manager\\Component\\Base Module\\User Scenario", "Mode", "1").ToString(), CultureInfo.InvariantCulture);
		}
		catch
		{
			value = 1;
		}
		Dispatcher.BeginInvoke((Action)(() =>
		{
			switch (value.ToString())
			{
			case "1":
				ModeIndex = 0;
				uxPreRB.IsChecked = true;
				Scenario_Index = 0;
				break;
			case "2":
				ModeIndex = 1;
				uxBalancedRB.IsChecked = true;
				Scenario_Index = 2;
				break;
			case "3":
				ModeIndex = 2;
				uxSilentRB.IsChecked = true;
				Scenario_Index = 2;
				break;
			case "4":
				ModeIndex = 3;
				uxBatteryRB.IsChecked = true;
				Scenario_Index = 3;
				break;
			}
		}));
	}

	private void MainWindow_ContentRendered(object sender, EventArgs e)
	{
		InitTrayIcon();
	}

	private void setGPU_Switch(int index)
	{
		cboBox_GraphicsSwithc.SelectedIndex = index;
	}

	private void WatcherACAIntelligentCH_EventArrived(object sender, EventArrivedEventArgs e)
	{
		object value = Registry.GetValue(App.__TEMP_FOLDER_PATH__, App.HookName, "0");
		if (value.ToString() == "1")
		{
			try
			{
				System.Windows.Application.Current.Dispatcher.Invoke(() =>
				{
					notifyIcon_DoubleClick(null, null);
				});
			}
			catch (Exception)
			{
			}
		}
		else if (value.ToString() == "2")
		{
			ResumeAutomatic();
		}
		NativeNamedPipeClient.WriteRegistry(NativeNamedPipeClient.RegistryRoot.LocalMachine, App.__TEMP_FOLDER_PATH_Service_, App.HookName, "0");
	}

	private void checkKLM()
	{
		try
		{
			connection_result = MSI_1562Led.Is1562Connected();
		}
		catch
		{
		}
		if (!connection_result)
		{
			try
			{
				connection_result = NB_4Zone.IsDeviceConnect();
			}
			catch
			{
			}
			if (!connection_result)
			{
				string directoryName = System.IO.Path.GetDirectoryName(KLM_Uninstall);
				Directory.SetCurrentDirectory(directoryName);
				Process process = new Process();
				process.StartInfo.FileName = KLM_Uninstall;
				process.StartInfo.UseShellExecute = true;
				process.StartInfo.RedirectStandardOutput = false;
				process.StartInfo.Arguments = "/VERYSILENT";
				process.EnableRaisingEvents = true;
				process.Start();
				Thread.Sleep(2000);
			}
		}
	}

	private void InitializeCliMode()
	{
		// CLI commands reuse ApplyActiveProfile but skip the WPF, performance monitor
		// and tray startup work that is only needed by the interactive window.
		Check_Fan();
		isSupportGPU_OC = false;
		Check_GPU(DetectNvidiaGpuName());
		aTimer = new System.Timers.Timer(1000.0);
		aTimer.Elapsed += ATimer_Elapsed;
		aTimer.AutoReset = false;
		aTimer.Enabled = false;
	}

	private static string DetectNvidiaGpuName()
	{
		try
		{
			using (ManagementObjectSearcher searcher = new ManagementObjectSearcher("SELECT Name FROM Win32_VideoController"))
			{
				string fallback = string.Empty;
				foreach (ManagementBaseObject item in searcher.Get())
				{
					string name = item["Name"] as string;
					if (string.IsNullOrEmpty(name))
					{
						continue;
					}
					if (name.IndexOf("nvidia", StringComparison.OrdinalIgnoreCase) >= 0)
					{
						return name;
					}
					if (fallback.Length == 0)
					{
						fallback = name;
					}
				}
				return fallback;
			}
		}
		catch
		{
			return string.Empty;
		}
	}

	private void Check_GPU()
	{
		if (_perfMon.isini)
		{
			SpinWait.SpinUntil(() => false, 3000);
		}
		Check_GPU(_perfMon.Nv_Card_Name);
	}

	private void Check_GPU(string gpuName)
	{
		bool flag = NativeNamedPipeClient.ConnectNamedPipeServer(IntPtr.Zero);
		bool flag2 = false;
		string gpuNameLower = (gpuName ?? string.Empty).ToLowerInvariant();
		if (gpuNameLower.IndexOf("nvidia geforce rtx 5090", StringComparison.InvariantCultureIgnoreCase) >= 0)
		{
			isSupportGPU_OC = true;
			flag2 = NativeNamedPipeClient.WriteRegistry(NativeNamedPipeClient.RegistryRoot.LocalMachine, "SOFTWARE\\WOW6432Node\\MSI\\Feature Manager\\Component\\Base Module\\Scenario", "GPU_Core_Preset", "0");
			flag2 = NativeNamedPipeClient.WriteRegistry(NativeNamedPipeClient.RegistryRoot.LocalMachine, "SOFTWARE\\WOW6432Node\\MSI\\Feature Manager\\Component\\Base Module\\Scenario", "GPU_VRAM_Preset", "0");
			flag2 = NativeNamedPipeClient.WriteRegistry(NativeNamedPipeClient.RegistryRoot.LocalMachine, "SOFTWARE\\WOW6432Node\\MSI\\Feature Manager\\Component\\Base Module\\Scenario", "High_GPU_Core", "0");
			flag2 = NativeNamedPipeClient.WriteRegistry(NativeNamedPipeClient.RegistryRoot.LocalMachine, "SOFTWARE\\WOW6432Node\\MSI\\Feature Manager\\Component\\Base Module\\Scenario", "High_GPU_VRAM", "0");
			flag2 = NativeNamedPipeClient.WriteRegistry(NativeNamedPipeClient.RegistryRoot.LocalMachine, "SOFTWARE\\WOW6432Node\\MSI\\Feature Manager\\Component\\Base Module\\Scenario", "GPU_Core_Maximum", "200");
			flag2 = NativeNamedPipeClient.WriteRegistry(NativeNamedPipeClient.RegistryRoot.LocalMachine, "SOFTWARE\\WOW6432Node\\MSI\\Feature Manager\\Component\\Base Module\\Scenario", "GPU_VRAM_Maximum", "200");
			flag2 = NativeNamedPipeClient.WriteRegistry(NativeNamedPipeClient.RegistryRoot.LocalMachine, "SOFTWARE\\WOW6432Node\\MSI\\Feature Manager\\Component\\Base Module\\Scenario", "GPU_Core_Minimum", "0");
			flag2 = NativeNamedPipeClient.WriteRegistry(NativeNamedPipeClient.RegistryRoot.LocalMachine, "SOFTWARE\\WOW6432Node\\MSI\\Feature Manager\\Component\\Base Module\\Scenario", "GPU_VRAM_Minimum", "0");
		}
		if (gpuNameLower.IndexOf("nvidia geforce rtx 5080", StringComparison.InvariantCultureIgnoreCase) >= 0)
		{
			isSupportGPU_OC = true;
			flag2 = NativeNamedPipeClient.WriteRegistry(NativeNamedPipeClient.RegistryRoot.LocalMachine, "SOFTWARE\\WOW6432Node\\MSI\\Feature Manager\\Component\\Base Module\\Scenario", "GPU_Core_Preset", "0");
			flag2 = NativeNamedPipeClient.WriteRegistry(NativeNamedPipeClient.RegistryRoot.LocalMachine, "SOFTWARE\\WOW6432Node\\MSI\\Feature Manager\\Component\\Base Module\\Scenario", "GPU_VRAM_Preset", "0");
			flag2 = NativeNamedPipeClient.WriteRegistry(NativeNamedPipeClient.RegistryRoot.LocalMachine, "SOFTWARE\\WOW6432Node\\MSI\\Feature Manager\\Component\\Base Module\\Scenario", "High_GPU_Core", "0");
			flag2 = NativeNamedPipeClient.WriteRegistry(NativeNamedPipeClient.RegistryRoot.LocalMachine, "SOFTWARE\\WOW6432Node\\MSI\\Feature Manager\\Component\\Base Module\\Scenario", "High_GPU_VRAM", "0");
			flag2 = NativeNamedPipeClient.WriteRegistry(NativeNamedPipeClient.RegistryRoot.LocalMachine, "SOFTWARE\\WOW6432Node\\MSI\\Feature Manager\\Component\\Base Module\\Scenario", "GPU_Core_Maximum", "200");
			flag2 = NativeNamedPipeClient.WriteRegistry(NativeNamedPipeClient.RegistryRoot.LocalMachine, "SOFTWARE\\WOW6432Node\\MSI\\Feature Manager\\Component\\Base Module\\Scenario", "GPU_VRAM_Maximum", "200");
			flag2 = NativeNamedPipeClient.WriteRegistry(NativeNamedPipeClient.RegistryRoot.LocalMachine, "SOFTWARE\\WOW6432Node\\MSI\\Feature Manager\\Component\\Base Module\\Scenario", "GPU_Core_Minimum", "0");
			flag2 = NativeNamedPipeClient.WriteRegistry(NativeNamedPipeClient.RegistryRoot.LocalMachine, "SOFTWARE\\WOW6432Node\\MSI\\Feature Manager\\Component\\Base Module\\Scenario", "GPU_VRAM_Minimum", "0");
		}
		if (gpuNameLower.IndexOf("nvidia geforce rtx 5070", StringComparison.InvariantCultureIgnoreCase) >= 0)
		{
			isSupportGPU_OC = true;
			flag2 = NativeNamedPipeClient.WriteRegistry(NativeNamedPipeClient.RegistryRoot.LocalMachine, "SOFTWARE\\WOW6432Node\\MSI\\Feature Manager\\Component\\Base Module\\Scenario", "GPU_Core_Preset", "0");
			flag2 = NativeNamedPipeClient.WriteRegistry(NativeNamedPipeClient.RegistryRoot.LocalMachine, "SOFTWARE\\WOW6432Node\\MSI\\Feature Manager\\Component\\Base Module\\Scenario", "GPU_VRAM_Preset", "0");
			flag2 = NativeNamedPipeClient.WriteRegistry(NativeNamedPipeClient.RegistryRoot.LocalMachine, "SOFTWARE\\WOW6432Node\\MSI\\Feature Manager\\Component\\Base Module\\Scenario", "High_GPU_Core", "0");
			flag2 = NativeNamedPipeClient.WriteRegistry(NativeNamedPipeClient.RegistryRoot.LocalMachine, "SOFTWARE\\WOW6432Node\\MSI\\Feature Manager\\Component\\Base Module\\Scenario", "High_GPU_VRAM", "0");
			flag2 = NativeNamedPipeClient.WriteRegistry(NativeNamedPipeClient.RegistryRoot.LocalMachine, "SOFTWARE\\WOW6432Node\\MSI\\Feature Manager\\Component\\Base Module\\Scenario", "GPU_Core_Maximum", "200");
			flag2 = NativeNamedPipeClient.WriteRegistry(NativeNamedPipeClient.RegistryRoot.LocalMachine, "SOFTWARE\\WOW6432Node\\MSI\\Feature Manager\\Component\\Base Module\\Scenario", "GPU_VRAM_Maximum", "200");
			flag2 = NativeNamedPipeClient.WriteRegistry(NativeNamedPipeClient.RegistryRoot.LocalMachine, "SOFTWARE\\WOW6432Node\\MSI\\Feature Manager\\Component\\Base Module\\Scenario", "GPU_Core_Minimum", "0");
			flag2 = NativeNamedPipeClient.WriteRegistry(NativeNamedPipeClient.RegistryRoot.LocalMachine, "SOFTWARE\\WOW6432Node\\MSI\\Feature Manager\\Component\\Base Module\\Scenario", "GPU_VRAM_Minimum", "0");
		}
		if (gpuNameLower.IndexOf("nvidia geforce rtx 5070 ti", StringComparison.InvariantCultureIgnoreCase) >= 0)
		{
			isSupportGPU_OC = true;
			flag2 = NativeNamedPipeClient.WriteRegistry(NativeNamedPipeClient.RegistryRoot.LocalMachine, "SOFTWARE\\WOW6432Node\\MSI\\Feature Manager\\Component\\Base Module\\Scenario", "GPU_Core_Preset", "0");
			flag2 = NativeNamedPipeClient.WriteRegistry(NativeNamedPipeClient.RegistryRoot.LocalMachine, "SOFTWARE\\WOW6432Node\\MSI\\Feature Manager\\Component\\Base Module\\Scenario", "GPU_VRAM_Preset", "0");
			flag2 = NativeNamedPipeClient.WriteRegistry(NativeNamedPipeClient.RegistryRoot.LocalMachine, "SOFTWARE\\WOW6432Node\\MSI\\Feature Manager\\Component\\Base Module\\Scenario", "High_GPU_Core", "0");
			flag2 = NativeNamedPipeClient.WriteRegistry(NativeNamedPipeClient.RegistryRoot.LocalMachine, "SOFTWARE\\WOW6432Node\\MSI\\Feature Manager\\Component\\Base Module\\Scenario", "High_GPU_VRAM", "0");
			flag2 = NativeNamedPipeClient.WriteRegistry(NativeNamedPipeClient.RegistryRoot.LocalMachine, "SOFTWARE\\WOW6432Node\\MSI\\Feature Manager\\Component\\Base Module\\Scenario", "GPU_Core_Maximum", "200");
			flag2 = NativeNamedPipeClient.WriteRegistry(NativeNamedPipeClient.RegistryRoot.LocalMachine, "SOFTWARE\\WOW6432Node\\MSI\\Feature Manager\\Component\\Base Module\\Scenario", "GPU_VRAM_Maximum", "200");
			flag2 = NativeNamedPipeClient.WriteRegistry(NativeNamedPipeClient.RegistryRoot.LocalMachine, "SOFTWARE\\WOW6432Node\\MSI\\Feature Manager\\Component\\Base Module\\Scenario", "GPU_Core_Minimum", "0");
			flag2 = NativeNamedPipeClient.WriteRegistry(NativeNamedPipeClient.RegistryRoot.LocalMachine, "SOFTWARE\\WOW6432Node\\MSI\\Feature Manager\\Component\\Base Module\\Scenario", "GPU_VRAM_Minimum", "0");
		}
		if (gpuNameLower.IndexOf("nvidia geforce rtx 5060", StringComparison.InvariantCultureIgnoreCase) >= 0)
		{
			isSupportGPU_OC = true;
			flag2 = NativeNamedPipeClient.WriteRegistry(NativeNamedPipeClient.RegistryRoot.LocalMachine, "SOFTWARE\\WOW6432Node\\MSI\\Feature Manager\\Component\\Base Module\\Scenario", "GPU_Core_Preset", "0");
			flag2 = NativeNamedPipeClient.WriteRegistry(NativeNamedPipeClient.RegistryRoot.LocalMachine, "SOFTWARE\\WOW6432Node\\MSI\\Feature Manager\\Component\\Base Module\\Scenario", "GPU_VRAM_Preset", "0");
			flag2 = NativeNamedPipeClient.WriteRegistry(NativeNamedPipeClient.RegistryRoot.LocalMachine, "SOFTWARE\\WOW6432Node\\MSI\\Feature Manager\\Component\\Base Module\\Scenario", "High_GPU_Core", "0");
			flag2 = NativeNamedPipeClient.WriteRegistry(NativeNamedPipeClient.RegistryRoot.LocalMachine, "SOFTWARE\\WOW6432Node\\MSI\\Feature Manager\\Component\\Base Module\\Scenario", "High_GPU_VRAM", "0");
			flag2 = NativeNamedPipeClient.WriteRegistry(NativeNamedPipeClient.RegistryRoot.LocalMachine, "SOFTWARE\\WOW6432Node\\MSI\\Feature Manager\\Component\\Base Module\\Scenario", "GPU_Core_Maximum", "200");
			flag2 = NativeNamedPipeClient.WriteRegistry(NativeNamedPipeClient.RegistryRoot.LocalMachine, "SOFTWARE\\WOW6432Node\\MSI\\Feature Manager\\Component\\Base Module\\Scenario", "GPU_VRAM_Maximum", "200");
			flag2 = NativeNamedPipeClient.WriteRegistry(NativeNamedPipeClient.RegistryRoot.LocalMachine, "SOFTWARE\\WOW6432Node\\MSI\\Feature Manager\\Component\\Base Module\\Scenario", "GPU_Core_Minimum", "0");
			flag2 = NativeNamedPipeClient.WriteRegistry(NativeNamedPipeClient.RegistryRoot.LocalMachine, "SOFTWARE\\WOW6432Node\\MSI\\Feature Manager\\Component\\Base Module\\Scenario", "GPU_VRAM_Minimum", "0");
		}
		if (gpuNameLower.IndexOf("nvidia geforce rtx 5050", StringComparison.InvariantCultureIgnoreCase) >= 0)
		{
			isSupportGPU_OC = true;
			flag2 = NativeNamedPipeClient.WriteRegistry(NativeNamedPipeClient.RegistryRoot.LocalMachine, "SOFTWARE\\WOW6432Node\\MSI\\Feature Manager\\Component\\Base Module\\Scenario", "GPU_Core_Preset", "0");
			flag2 = NativeNamedPipeClient.WriteRegistry(NativeNamedPipeClient.RegistryRoot.LocalMachine, "SOFTWARE\\WOW6432Node\\MSI\\Feature Manager\\Component\\Base Module\\Scenario", "GPU_VRAM_Preset", "0");
			flag2 = NativeNamedPipeClient.WriteRegistry(NativeNamedPipeClient.RegistryRoot.LocalMachine, "SOFTWARE\\WOW6432Node\\MSI\\Feature Manager\\Component\\Base Module\\Scenario", "High_GPU_Core", "0");
			flag2 = NativeNamedPipeClient.WriteRegistry(NativeNamedPipeClient.RegistryRoot.LocalMachine, "SOFTWARE\\WOW6432Node\\MSI\\Feature Manager\\Component\\Base Module\\Scenario", "High_GPU_VRAM", "0");
			flag2 = NativeNamedPipeClient.WriteRegistry(NativeNamedPipeClient.RegistryRoot.LocalMachine, "SOFTWARE\\WOW6432Node\\MSI\\Feature Manager\\Component\\Base Module\\Scenario", "GPU_Core_Maximum", "200");
			flag2 = NativeNamedPipeClient.WriteRegistry(NativeNamedPipeClient.RegistryRoot.LocalMachine, "SOFTWARE\\WOW6432Node\\MSI\\Feature Manager\\Component\\Base Module\\Scenario", "GPU_VRAM_Maximum", "200");
			flag2 = NativeNamedPipeClient.WriteRegistry(NativeNamedPipeClient.RegistryRoot.LocalMachine, "SOFTWARE\\WOW6432Node\\MSI\\Feature Manager\\Component\\Base Module\\Scenario", "GPU_Core_Minimum", "0");
			flag2 = NativeNamedPipeClient.WriteRegistry(NativeNamedPipeClient.RegistryRoot.LocalMachine, "SOFTWARE\\WOW6432Node\\MSI\\Feature Manager\\Component\\Base Module\\Scenario", "GPU_VRAM_Minimum", "0");
		}
		if (gpuNameLower.IndexOf("nvidia geforce rtx 4090", StringComparison.InvariantCultureIgnoreCase) >= 0)
		{
			isSupportGPU_OC = true;
			flag2 = NativeNamedPipeClient.WriteRegistry(NativeNamedPipeClient.RegistryRoot.LocalMachine, "SOFTWARE\\WOW6432Node\\MSI\\Feature Manager\\Component\\Base Module\\Scenario", "GPU_Core_Preset", "100");
			flag2 = NativeNamedPipeClient.WriteRegistry(NativeNamedPipeClient.RegistryRoot.LocalMachine, "SOFTWARE\\WOW6432Node\\MSI\\Feature Manager\\Component\\Base Module\\Scenario", "GPU_VRAM_Preset", "0");
			flag2 = NativeNamedPipeClient.WriteRegistry(NativeNamedPipeClient.RegistryRoot.LocalMachine, "SOFTWARE\\WOW6432Node\\MSI\\Feature Manager\\Component\\Base Module\\Scenario", "High_GPU_Core", "100");
			flag2 = NativeNamedPipeClient.WriteRegistry(NativeNamedPipeClient.RegistryRoot.LocalMachine, "SOFTWARE\\WOW6432Node\\MSI\\Feature Manager\\Component\\Base Module\\Scenario", "High_GPU_VRAM", "0");
			flag2 = NativeNamedPipeClient.WriteRegistry(NativeNamedPipeClient.RegistryRoot.LocalMachine, "SOFTWARE\\WOW6432Node\\MSI\\Feature Manager\\Component\\Base Module\\Scenario", "GPU_Core_Maximum", "200");
			flag2 = NativeNamedPipeClient.WriteRegistry(NativeNamedPipeClient.RegistryRoot.LocalMachine, "SOFTWARE\\WOW6432Node\\MSI\\Feature Manager\\Component\\Base Module\\Scenario", "GPU_VRAM_Maximum", "200");
			flag2 = NativeNamedPipeClient.WriteRegistry(NativeNamedPipeClient.RegistryRoot.LocalMachine, "SOFTWARE\\WOW6432Node\\MSI\\Feature Manager\\Component\\Base Module\\Scenario", "GPU_Core_Minimum", "0");
			flag2 = NativeNamedPipeClient.WriteRegistry(NativeNamedPipeClient.RegistryRoot.LocalMachine, "SOFTWARE\\WOW6432Node\\MSI\\Feature Manager\\Component\\Base Module\\Scenario", "GPU_VRAM_Minimum", "0");
		}
		if (gpuNameLower.IndexOf("nvidia geforce rtx 4080", StringComparison.InvariantCultureIgnoreCase) >= 0)
		{
			isSupportGPU_OC = true;
			flag2 = NativeNamedPipeClient.WriteRegistry(NativeNamedPipeClient.RegistryRoot.LocalMachine, "SOFTWARE\\WOW6432Node\\MSI\\Feature Manager\\Component\\Base Module\\Scenario", "GPU_Core_Preset", "100");
			flag2 = NativeNamedPipeClient.WriteRegistry(NativeNamedPipeClient.RegistryRoot.LocalMachine, "SOFTWARE\\WOW6432Node\\MSI\\Feature Manager\\Component\\Base Module\\Scenario", "GPU_VRAM_Preset", "0");
			flag2 = NativeNamedPipeClient.WriteRegistry(NativeNamedPipeClient.RegistryRoot.LocalMachine, "SOFTWARE\\WOW6432Node\\MSI\\Feature Manager\\Component\\Base Module\\Scenario", "High_GPU_Core", "100");
			flag2 = NativeNamedPipeClient.WriteRegistry(NativeNamedPipeClient.RegistryRoot.LocalMachine, "SOFTWARE\\WOW6432Node\\MSI\\Feature Manager\\Component\\Base Module\\Scenario", "High_GPU_VRAM", "0");
			flag2 = NativeNamedPipeClient.WriteRegistry(NativeNamedPipeClient.RegistryRoot.LocalMachine, "SOFTWARE\\WOW6432Node\\MSI\\Feature Manager\\Component\\Base Module\\Scenario", "GPU_Core_Maximum", "200");
			flag2 = NativeNamedPipeClient.WriteRegistry(NativeNamedPipeClient.RegistryRoot.LocalMachine, "SOFTWARE\\WOW6432Node\\MSI\\Feature Manager\\Component\\Base Module\\Scenario", "GPU_VRAM_Maximum", "200");
			flag2 = NativeNamedPipeClient.WriteRegistry(NativeNamedPipeClient.RegistryRoot.LocalMachine, "SOFTWARE\\WOW6432Node\\MSI\\Feature Manager\\Component\\Base Module\\Scenario", "GPU_Core_Minimum", "0");
			flag2 = NativeNamedPipeClient.WriteRegistry(NativeNamedPipeClient.RegistryRoot.LocalMachine, "SOFTWARE\\WOW6432Node\\MSI\\Feature Manager\\Component\\Base Module\\Scenario", "GPU_VRAM_Minimum", "0");
		}
		if (gpuNameLower.IndexOf("nvidia geforce rtx 4070", StringComparison.InvariantCultureIgnoreCase) >= 0)
		{
			isSupportGPU_OC = true;
			flag2 = NativeNamedPipeClient.WriteRegistry(NativeNamedPipeClient.RegistryRoot.LocalMachine, "SOFTWARE\\WOW6432Node\\MSI\\Feature Manager\\Component\\Base Module\\Scenario", "GPU_Core_Preset", "100");
			flag2 = NativeNamedPipeClient.WriteRegistry(NativeNamedPipeClient.RegistryRoot.LocalMachine, "SOFTWARE\\WOW6432Node\\MSI\\Feature Manager\\Component\\Base Module\\Scenario", "GPU_VRAM_Preset", "0");
			flag2 = NativeNamedPipeClient.WriteRegistry(NativeNamedPipeClient.RegistryRoot.LocalMachine, "SOFTWARE\\WOW6432Node\\MSI\\Feature Manager\\Component\\Base Module\\Scenario", "High_GPU_Core", "100");
			flag2 = NativeNamedPipeClient.WriteRegistry(NativeNamedPipeClient.RegistryRoot.LocalMachine, "SOFTWARE\\WOW6432Node\\MSI\\Feature Manager\\Component\\Base Module\\Scenario", "High_GPU_VRAM", "0");
			flag2 = NativeNamedPipeClient.WriteRegistry(NativeNamedPipeClient.RegistryRoot.LocalMachine, "SOFTWARE\\WOW6432Node\\MSI\\Feature Manager\\Component\\Base Module\\Scenario", "GPU_Core_Maximum", "200");
			flag2 = NativeNamedPipeClient.WriteRegistry(NativeNamedPipeClient.RegistryRoot.LocalMachine, "SOFTWARE\\WOW6432Node\\MSI\\Feature Manager\\Component\\Base Module\\Scenario", "GPU_VRAM_Maximum", "200");
			flag2 = NativeNamedPipeClient.WriteRegistry(NativeNamedPipeClient.RegistryRoot.LocalMachine, "SOFTWARE\\WOW6432Node\\MSI\\Feature Manager\\Component\\Base Module\\Scenario", "GPU_Core_Minimum", "0");
			flag2 = NativeNamedPipeClient.WriteRegistry(NativeNamedPipeClient.RegistryRoot.LocalMachine, "SOFTWARE\\WOW6432Node\\MSI\\Feature Manager\\Component\\Base Module\\Scenario", "GPU_VRAM_Minimum", "0");
		}
		if (gpuNameLower.IndexOf("nvidia geforce rtx 4060", StringComparison.InvariantCultureIgnoreCase) >= 0)
		{
			isSupportGPU_OC = true;
			flag2 = NativeNamedPipeClient.WriteRegistry(NativeNamedPipeClient.RegistryRoot.LocalMachine, "SOFTWARE\\WOW6432Node\\MSI\\Feature Manager\\Component\\Base Module\\Scenario", "GPU_Core_Preset", "100");
			flag2 = NativeNamedPipeClient.WriteRegistry(NativeNamedPipeClient.RegistryRoot.LocalMachine, "SOFTWARE\\WOW6432Node\\MSI\\Feature Manager\\Component\\Base Module\\Scenario", "GPU_VRAM_Preset", "0");
			flag2 = NativeNamedPipeClient.WriteRegistry(NativeNamedPipeClient.RegistryRoot.LocalMachine, "SOFTWARE\\WOW6432Node\\MSI\\Feature Manager\\Component\\Base Module\\Scenario", "High_GPU_Core", "100");
			flag2 = NativeNamedPipeClient.WriteRegistry(NativeNamedPipeClient.RegistryRoot.LocalMachine, "SOFTWARE\\WOW6432Node\\MSI\\Feature Manager\\Component\\Base Module\\Scenario", "High_GPU_VRAM", "0");
			flag2 = NativeNamedPipeClient.WriteRegistry(NativeNamedPipeClient.RegistryRoot.LocalMachine, "SOFTWARE\\WOW6432Node\\MSI\\Feature Manager\\Component\\Base Module\\Scenario", "GPU_Core_Maximum", "200");
			flag2 = NativeNamedPipeClient.WriteRegistry(NativeNamedPipeClient.RegistryRoot.LocalMachine, "SOFTWARE\\WOW6432Node\\MSI\\Feature Manager\\Component\\Base Module\\Scenario", "GPU_VRAM_Maximum", "200");
			flag2 = NativeNamedPipeClient.WriteRegistry(NativeNamedPipeClient.RegistryRoot.LocalMachine, "SOFTWARE\\WOW6432Node\\MSI\\Feature Manager\\Component\\Base Module\\Scenario", "GPU_Core_Minimum", "0");
			flag2 = NativeNamedPipeClient.WriteRegistry(NativeNamedPipeClient.RegistryRoot.LocalMachine, "SOFTWARE\\WOW6432Node\\MSI\\Feature Manager\\Component\\Base Module\\Scenario", "GPU_VRAM_Minimum", "0");
		}
	}

	private void Check_Fan(bool isReCheck = false)
	{
		string text = "";
		if (App.isNewEC)
		{
			bool readSuccess = false;
			byte[] bytes = NativeNamedPipeClient.WMI2.Get_EC(out readSuccess);
			text = Encoding.UTF8.GetString(bytes, 1, 28);
		}
		else
		{
			text = "noADL";
		}
		string empty = string.Empty;
		try
		{
			empty = Registry.GetValue("HKEY_LOCAL_MACHINE\\SOFTWARE\\WOW6432Node\\MSI\\Feature Manager\\Component\\Base Module\\Scenario", "ECversion", "").ToString();
		}
		catch
		{
			empty = "";
		}
		if (!isReCheck && !(empty != text))
		{
			return;
		}
		bool flag = NativeNamedPipeClient.ConnectNamedPipeServer(IntPtr.Zero);
		bool flag2 = NativeNamedPipeClient.WriteRegistry(NativeNamedPipeClient.RegistryRoot.LocalMachine, "SOFTWARE\\WOW6432Node\\MSI\\Feature Manager\\Component\\Base Module\\Scenario", "ECversion", text);
		string text2 = "";
		string text3 = "";
		int num = 0;
		if (App.isNewEC)
		{
			bool readSuccess2 = false;
			byte[] array = NativeNamedPipeClient.WMI2.Get_Temperature(1, out readSuccess2);
			if (readSuccess2)
			{
				text2 = text2 + array[0] + ";";
				text2 = text2 + array[3] + ";";
				text2 = text2 + array[4] + ";";
				text2 = text2 + array[5] + ";";
				text2 = text2 + array[6] + ";";
				text2 = text2 + array[7] + ";";
			}
			readSuccess2 = false;
			byte[] array2 = NativeNamedPipeClient.WMI2.Get_Fan(1, out readSuccess2);
			if (readSuccess2 && readSuccess2)
			{
				text3 = text3 + array2[1] + ";";
				text3 = text3 + array2[2] + ";";
				text3 = text3 + array2[3] + ";";
				text3 = text3 + array2[4] + ";";
				text3 = text3 + array2[5] + ";";
				text3 = text3 + array2[6] + ";";
			}
		}
		else
		{
			ManagementObjectSearcher managementObjectSearcher = new ManagementObjectSearcher("root\\WMI", "SELECT * FROM MSI_CPU");
			num = 0;
			foreach (ManagementObject item in managementObjectSearcher.Get())
			{
				switch (num)
				{
				case 4:
					text2 = text2 + item["CPU"].ToString() + ";";
					break;
				case 5:
					text2 = text2 + item["CPU"].ToString() + ";";
					break;
				case 6:
					text2 = text2 + item["CPU"].ToString() + ";";
					break;
				case 7:
					text2 = text2 + item["CPU"].ToString() + ";";
					break;
				case 8:
					text2 = text2 + item["CPU"].ToString() + ";";
					break;
				case 9:
					text2 = text2 + item["CPU"].ToString() + ";";
					break;
				case 11:
					text3 = item["CPU"].ToString() + ";";
					break;
				case 12:
					text3 = text3 + item["CPU"].ToString() + ";";
					break;
				case 13:
					text3 = text3 + item["CPU"].ToString() + ";";
					break;
				case 14:
					text3 = text3 + item["CPU"].ToString() + ";";
					break;
				case 15:
					text3 = text3 + item["CPU"].ToString() + ";";
					break;
				case 16:
					text3 = text3 + item["CPU"].ToString() + ";";
					break;
				}
				num++;
			}
		}
		if (App.isNewEC)
		{
			bool readSuccess3 = false;
			byte[] array3 = NativeNamedPipeClient.WMI2.Get_Temperature(2, out readSuccess3);
			if (readSuccess3)
			{
				text2 = text2 + array3[0] + ";";
				text2 = text2 + array3[3] + ";";
				text2 = text2 + array3[4] + ";";
				text2 = text2 + array3[5] + ";";
				text2 = text2 + array3[6] + ";";
				text2 = text2 + array3[7] + ";";
			}
			readSuccess3 = false;
			byte[] array4 = NativeNamedPipeClient.WMI2.Get_Fan(2, out readSuccess3);
			if (readSuccess3 && readSuccess3)
			{
				text3 = text3 + array4[1] + ";";
				text3 = text3 + array4[2] + ";";
				text3 = text3 + array4[3] + ";";
				text3 = text3 + array4[4] + ";";
				text3 = text3 + array4[5] + ";";
				text3 = text3 + array4[6] + ";";
			}
		}
		else
		{
			ManagementObjectSearcher managementObjectSearcher2 = new ManagementObjectSearcher("root\\WMI", "SELECT * FROM MSI_VGA");
			num = 0;
			foreach (ManagementObject item2 in managementObjectSearcher2.Get())
			{
				switch (num)
				{
				case 4:
					text2 = text2 + item2["VGA"].ToString() + ";";
					break;
				case 5:
					text2 = text2 + item2["VGA"].ToString() + ";";
					break;
				case 6:
					text2 = text2 + item2["VGA"].ToString() + ";";
					break;
				case 7:
					text2 = text2 + item2["VGA"].ToString() + ";";
					break;
				case 8:
					text2 = text2 + item2["VGA"].ToString() + ";";
					break;
				case 9:
					text2 += item2["VGA"].ToString();
					break;
				case 11:
					text3 = text3 + item2["VGA"].ToString() + ";";
					break;
				case 12:
					text3 = text3 + item2["VGA"].ToString() + ";";
					break;
				case 13:
					text3 = text3 + item2["VGA"].ToString() + ";";
					break;
				case 14:
					text3 = text3 + item2["VGA"].ToString() + ";";
					break;
				case 15:
					text3 = text3 + item2["VGA"].ToString() + ";";
					break;
				case 16:
					text3 += item2["VGA"].ToString();
					break;
				}
				num++;
			}
		}
		flag2 = NativeNamedPipeClient.WriteRegistry(NativeNamedPipeClient.RegistryRoot.LocalMachine, "SOFTWARE\\WOW6432Node\\MSI\\Feature Manager\\Component\\Base Module\\Scenario", "Default_Temp", text2);
		flag2 = NativeNamedPipeClient.WriteRegistry(NativeNamedPipeClient.RegistryRoot.LocalMachine, "SOFTWARE\\WOW6432Node\\MSI\\Feature Manager\\Component\\Base Module\\Scenario", "Default_Fan", text3);
		flag2 = NativeNamedPipeClient.WriteRegistry(NativeNamedPipeClient.RegistryRoot.LocalMachine, "SOFTWARE\\WOW6432Node\\MSI\\Feature Manager\\Component\\Base Module\\Scenario", "High_Fan", text3);
	}

	private static void controlGPU(string GPUOC, string MemoryOC)
	{
		if (GPUOC == oldGPU_OC_Value && MemoryOC == oldGPU_Memory_Value)
		{
			return;
		}
		try
		{
			int processID = -1;
			bool runSuccess = false;
			ProcessStartInfo processStartInfo = new ProcessStartInfo();
			processStartInfo.FileName = System.Windows.Forms.Application.StartupPath + "\\gpuControl.exe";
			processStartInfo.Arguments = GPUOC + " " + MemoryOC;
			string text = NativeNamedPipeClient.RunExecutableByService(processStartInfo, out processID, out runSuccess);
		}
		catch
		{
		}
	}

	public void setFan(int fanMode)
	{
		switch (fanMode)
		{
		case 0:
		{
			string empty2 = string.Empty;
			try
			{
				empty2 = Registry.GetValue("HKEY_LOCAL_MACHINE\\SOFTWARE\\WOW6432Node\\MSI\\Feature Manager\\Component\\Base Module\\Scenario", "Default_Fan", "").ToString();
			}
			catch
			{
				empty2 = "";
			}
			IsCoolerBoost = false;
			fan_UserOrDefault(empty2);
			Auto_Fan();
			break;
		}
		case 1:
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
			fan_UserOrDefault(empty);
			IsCoolerBoost = false;
			break;
		}
		case 2:
			IsCoolerBoost = true;
			break;
		}
	}

	public static void Auto_Fan()
	{
		if (App.isNewEC)
		{
			bool readSuccess = false;
			byte[] array = NativeNamedPipeClient.WMI2.Get_Data(212, out readSuccess);
			byte b = 0;
			if (readSuccess)
			{
				array[0] = array[0].SetBit(7, value: false);
			}
			if (!NativeNamedPipeClient.WMI2.Set_Data(212, new byte[1] { b }))
			{
				Console.WriteLine($"Failed to write data {b} into EC address 0xD4. ");
			}
			return;
		}
		int num = 0;
		try
		{
			ManagementObjectSearcher managementObjectSearcher = new ManagementObjectSearcher("root\\WMI", "SELECT * FROM MSI_System");
			foreach (ManagementObject item in managementObjectSearcher.Get())
			{
				if (num == 9)
				{
					if (int.TryParse(item["System"].ToString(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var result))
					{
					}
					result &= 0x7F;
					item.SetPropertyValue("System", result);
					item.Put();
					break;
				}
				num++;
			}
		}
		catch (Exception)
		{
		}
	}

	private void fan_UserOrDefault(string fanValue)
	{
		string[] array = fanValue.Split(';');
		if (array.Count() > 8)
		{
			Adv_Fan(isCPU: true, int.Parse(array[0]), int.Parse(array[1]), int.Parse(array[2]), int.Parse(array[3]), int.Parse(array[4]), int.Parse(array[5]));
			Adv_Fan(isCPU: false, int.Parse(array[6]), int.Parse(array[7]), int.Parse(array[8]), int.Parse(array[9]), int.Parse(array[10]), int.Parse(array[11]));
		}
		else
		{
			Check_Fan(isReCheck: true);
		}
	}

	private static void Adv_Fan(bool isCPU, int value0, int value1, int value2, int value3, int value4, int value5)
	{
		if (App.isNewEC)
		{
			byte b = 1;
			if (!isCPU)
			{
				b = 2;
			}
			bool readSuccess = false;
			byte[] array = NativeNamedPipeClient.WMI2.Get_Fan(b, out readSuccess);
			if (readSuccess)
			{
				array[1] = (byte)value0;
				array[2] = (byte)value1;
				array[3] = (byte)value2;
				array[4] = (byte)value3;
				array[5] = (byte)value4;
				array[6] = (byte)value5;
			}
			else
			{
				Console.WriteLine($"Failed to read data by Get_Fan({b}) method. ");
			}
			if (NativeNamedPipeClient.WMI2.Set_Fan(b, array))
			{
			}
			bool readSuccess2 = false;
			byte[] array2 = NativeNamedPipeClient.WMI2.Get_AP(1, out readSuccess2);
			byte b2 = 0;
			if (readSuccess2)
			{
				b2 = array2[0];
				b2 = b2.SetBit(7, value: true);
			}
			if (!NativeNamedPipeClient.WMI2.Set_Data(212, new byte[1] { b2 }))
			{
				Console.WriteLine($"Failed to write data {b2} into EC address 0xD4. ");
			}
			return;
		}
		int num = 0;
		string propertyName = "CPU";
		ManagementObjectSearcher managementObjectSearcher;
		if (!isCPU)
		{
			propertyName = "VGA";
			managementObjectSearcher = new ManagementObjectSearcher("root\\WMI", "SELECT * FROM MSI_VGA");
		}
		else
		{
			managementObjectSearcher = new ManagementObjectSearcher("root\\WMI", "SELECT * FROM MSI_CPU");
		}
		try
		{
			foreach (ManagementObject item in managementObjectSearcher.Get())
			{
				switch (num)
				{
				case 11:
					item.SetPropertyValue(propertyName, value0);
					item.Put();
					break;
				case 12:
					item.SetPropertyValue(propertyName, value1);
					item.Put();
					break;
				case 13:
					item.SetPropertyValue(propertyName, value2);
					item.Put();
					break;
				case 14:
					item.SetPropertyValue(propertyName, value3);
					item.Put();
					break;
				case 15:
					item.SetPropertyValue(propertyName, value4);
					item.Put();
					break;
				case 16:
					item.SetPropertyValue(propertyName, value5);
					item.Put();
					break;
				}
				num++;
			}
			num = 0;
			ManagementObjectSearcher managementObjectSearcher2 = new ManagementObjectSearcher("root\\WMI", "SELECT * FROM MSI_System");
			foreach (ManagementObject item2 in managementObjectSearcher2.Get())
			{
				if (num == 9)
				{
					if (int.TryParse(item2["System"].ToString(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var result))
					{
						result |= 0x80;
						item2.SetPropertyValue("System", result);
						item2.Put();
					}
					break;
				}
				num++;
			}
		}
		catch (Exception)
		{
		}
	}

	private void CboBox_GraphicsSwithc_SelectionChanged(object sender, SelectionChangedEventArgs e)
	{
		if (bool_Graphics_switch)
		{
			return;
		}
		bool_Graphics_switch = true;
		GPU_Swtich_Window gPU_Swtich_Window = new GPU_Swtich_Window();
		gPU_Swtich_Window.VGAType = VGA_Type;
		gPU_Swtich_Window.New_GPU_Switch = isSupport_New_GPU_Switch;
		gPU_Swtich_Window.CurrentGPU_Switch_Status = getGPU_Switch();
		gPU_Swtich_Window.ShowDialog();
		if (gPU_Swtich_Window.returnValue)
		{
			if (isSupport_New_GPU_Switch)
			{
				NativeNamedPipeClient.WriteRegistry(NativeNamedPipeClient.RegistryRoot.LocalMachine, "SOFTWARE\\WOW6432Node\\MSI\\Feature Manager\\Component\\Base Module\\User Scenario", "FW_GPU_CH", cboBox_GraphicsSwithc.SelectedIndex.ToString());
				Thread.Sleep(1000);
			}
			if (App.isNewEC)
			{
				bool readSuccess = false;
				byte[] array = NativeNamedPipeClient.WMI2.Get_AP(0, out readSuccess);
				if (readSuccess)
				{
					byte b = array[1];
					b = b.SetBit(0, value: false);
					b = b.SetBit(1, value: false);
					b = b.SetBit(0, value: true);
					if (!NativeNamedPipeClient.WMI2.Set_Data(209, new byte[1] { b }))
					{
						Console.WriteLine($"Failed to write data {b} into EC address 0xD1. ");
					}
				}
			}
			else
			{
				SCM.SetWMIValue("Graphics_switch", OnOff: true);
			}
			Thread.Sleep(2000);
			int num = 0;
			if (App.isNewEC)
			{
				bool readSuccess2 = false;
				byte[] array2 = NativeNamedPipeClient.WMI2.Get_AP(0, out readSuccess2);
				if (readSuccess2)
				{
					if (array2[1].GetBit(1))
					{
						if (!NativeNamedPipeClient.WMI2.Set_Data(190, new byte[1] { 2 }))
						{
							Console.WriteLine($"Failed to write data {2} into EC address 0xBE. ");
						}
						num = 1;
					}
					else
					{
						num = 0;
					}
				}
			}
			else if ((SCM.LoadWMIValue("MSI_System", 4) & 2) == 2)
			{
				SCM.SetWMIValue("S5_Wakeup_time", OnOff: true);
				num = 1;
			}
			else
			{
				num = 0;
			}
			if (num == 1)
			{
				try
				{
					Process.Start("C:\\WINDOWS\\system32\\shutdown.exe", "-f -s -t 0");
				}
				catch
				{
					System.Windows.Forms.MessageBox.Show("Please restart computer to apply this setting.");
					if (isSupport_New_GPU_Switch)
					{
						cboBox_GraphicsSwithc.SelectedIndex = currentGPU_Switch_Status;
					}
					else if (cboBox_GraphicsSwithc.SelectedIndex == 1)
					{
						cboBox_GraphicsSwithc.SelectedIndex = 0;
					}
					else
					{
						cboBox_GraphicsSwithc.SelectedIndex = 1;
					}
				}
			}
			else
			{
				System.Windows.Forms.MessageBox.Show("Process is fail, please try again.");
				if (isSupport_New_GPU_Switch)
				{
					cboBox_GraphicsSwithc.SelectedIndex = currentGPU_Switch_Status;
				}
				else if (cboBox_GraphicsSwithc.SelectedIndex == 1)
				{
					cboBox_GraphicsSwithc.SelectedIndex = 0;
				}
				else
				{
					cboBox_GraphicsSwithc.SelectedIndex = 1;
				}
			}
		}
		else if (isSupport_New_GPU_Switch)
		{
			cboBox_GraphicsSwithc.SelectedIndex = currentGPU_Switch_Status;
		}
		else if (cboBox_GraphicsSwithc.SelectedIndex == 1)
		{
			cboBox_GraphicsSwithc.SelectedIndex = 0;
		}
		else
		{
			cboBox_GraphicsSwithc.SelectedIndex = 1;
		}
		bool_Graphics_switch = false;
	}

	private int getGPU_Switch()
	{
		int num = 0;
		return cboBox_GraphicsSwithc.SelectedIndex;
	}

	private void ATimer_Elapsed(object sender, ElapsedEventArgs e)
	{
		try
		{
			ApplyActiveProfile();
		}
		catch (Exception ex)
		{
			if (cliMode)
			{
				applyError = ex;
				applyFinished.Set();
				return;
			}
			throw;
		}
		applyFinished.Set();
	}

	private void ApplyActiveProfile()
	{
		if (isfisr)
		{
			isfisr = false;
			Shift_Data = new Shift(App.isNewEC);
			Shift_Data.InitiateShiftMode();
		}
		setSilent();
		setLED();
		setShift(Scenario_Index);
		if (ModeIndex == 0)
		{
			setFan(1);
			if (isSupportGPU_OC)
			{
				string gPUOC = RegeditValue("High_GPU_Core").ToString();
				string memoryOC = RegeditValue("High_GPU_VRAM").ToString();
				controlGPU(gPUOC, memoryOC);
			}
		}
		else
		{
			setFan(0);
			if (isSupportGPU_OC)
			{
				controlGPU("0", "0");
			}
		}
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

	private void WMIEventWatcher_EventArrived(object sender, EventArrivedEventArgs e)
	{
		ManagementBaseObject newEvent = e.NewEvent;
		int wMIEvent = int.Parse(newEvent["MSIEvt"].ToString(), CultureInfo.InvariantCulture);
		WMIEventMath(wMIEvent);
	}

	private void WMIEventMath(int WMIEvent)
	{
		switch ((WMIEventCode)(WMIEvent & 0xFF))
		{
		case WMIEventCode.ShiftingSpeed:
		{
			int num = ModeIndex + 1;
			num %= 4;
			ModeIndex = num;
			bool flag3 = NativeNamedPipeClient.ConnectNamedPipeServer(IntPtr.Zero);
			bool flag4 = NativeNamedPipeClient.WriteRegistry(NativeNamedPipeClient.RegistryRoot.LocalMachine, "SOFTWARE\\WOW6432Node\\MSI\\Feature Manager\\Component\\Base Module\\User Scenario", "OSD", ModeIndex.ToString());
			flag4 = NativeNamedPipeClient.WriteRegistry(NativeNamedPipeClient.RegistryRoot.LocalMachine, "SOFTWARE\\WOW6432Node\\MSI\\Feature Manager\\Component\\Base Module\\User Scenario", "Mode", (ModeIndex + 1).ToString());
			Dispatcher.BeginInvoke((Action)(() =>
			{
				switch (ModeIndex)
				{
				case 0:
					uxPreRB.IsChecked = true;
					Scenario_Index = 0;
					break;
				case 1:
					uxBalancedRB.IsChecked = true;
					Scenario_Index = 2;
					break;
				case 2:
					uxSilentRB.IsChecked = true;
					Scenario_Index = 2;
					break;
				case 3:
					uxBatteryRB.IsChecked = true;
					Scenario_Index = 3;
					break;
				}
			}));
			aTimer.Stop();
			aTimer.Start();
			break;
		}
		case WMIEventCode.WMIEvent_ECO:
		{
			ModeIndex = 3;
			bool flag = NativeNamedPipeClient.ConnectNamedPipeServer(IntPtr.Zero);
			bool flag2 = NativeNamedPipeClient.WriteRegistry(NativeNamedPipeClient.RegistryRoot.LocalMachine, "SOFTWARE\\WOW6432Node\\MSI\\Feature Manager\\Component\\Base Module\\User Scenario", "OSD", ModeIndex.ToString());
			flag2 = NativeNamedPipeClient.WriteRegistry(NativeNamedPipeClient.RegistryRoot.LocalMachine, "SOFTWARE\\WOW6432Node\\MSI\\Feature Manager\\Component\\Base Module\\User Scenario", "Mode", (ModeIndex + 1).ToString());
			Dispatcher.BeginInvoke((Action)(() =>
			{
				uxBatteryRB.IsChecked = true;
				Scenario_Index = 3;
			}));
			aTimer.Stop();
			aTimer.Start();
			break;
		}
		case WMIEventCode.DeviceKey:
			Dispatcher.BeginInvoke((Action)(() =>
			{
				notifyIcon_DoubleClick(null, null);
			}));
			break;
		case WMIEventCode.Crosshair:
			Dispatcher.BeginInvoke((Action)(() =>
			{
				uxCDcb.IsChecked = !uxCDcb.IsChecked;
				if (uxCDcb.IsChecked == true)
				{
					UxCDcb_Checked(null, null);
				}
				else
				{
					UxCDcb_Unchecked(null, null);
				}
			}));
			break;
		case WMIEventCode.UserDefine:
			Dispatcher.BeginInvoke((Action)(() =>
			{
				notifyIcon_DoubleClick(null, null);
			}));
			break;
		}
	}

	private void MainWindow_SourceInitialized(object sender, EventArgs e)
	{
		RegisterSuspendResumeNotification();
		IntPtr handle = new WindowInteropHelper(this).Handle;
		HwndSource.FromHwnd(handle).AddHook(WndProc);
	}

	[DllImport("User32", CallingConvention = CallingConvention.StdCall, SetLastError = true)]
	private static extern IntPtr RegisterSuspendResumeNotification(IntPtr hRecipient, int Flags);

	private void RegisterSuspendResumeNotification()
	{
		IntPtr handle = new WindowInteropHelper(System.Windows.Application.Current.Windows[0]).Handle;
		hSLEEPRESUME = RegisterSuspendResumeNotification(handle, 0);
	}

	private IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
	{
		if (msg == 536)
		{
			OnPowerBroadcast(wParam, lParam);
		}
		return IntPtr.Zero;
	}

	private void OnPowerBroadcast(IntPtr wParam, IntPtr lParam)
	{
		if ((int)wParam == 7)
		{
			ResumeAutomatic();
		}
	}

	private void OnPowerChange(object s, PowerModeChangedEventArgs e)
	{
		PowerModes mode = e.Mode;
		PowerModes powerModes = mode;
		if (powerModes == PowerModes.Resume)
		{
			ResumeAutomatic();
		}
	}

	private void UxContentRect_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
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

	private void UxMinBtn_Click(object sender, RoutedEventArgs e)
	{
		WindowState = WindowState.Minimized;
	}

	private void UxCloseBtn_Click(object sender, RoutedEventArgs e)
	{
		Visibility = Visibility.Hidden;
		Hide();
	}

	private void InitTrayIcon()
	{
		notifyIcon.BalloonTipTitle = "Feature Manager " + Assembly.GetExecutingAssembly().GetName().Version.ToString();
		notifyIcon.BalloonTipIcon = ToolTipIcon.None;
		notifyIcon.Text = "Feature Manager " + Assembly.GetExecutingAssembly().GetName().Version.ToString();
		notifyIcon.Icon = Feature_Manager.Properties.Resources.Feature_Manager;
		notifyIcon.DoubleClick += notifyIcon_DoubleClick;
		notifyIcon.Visible = true;
		System.Windows.Forms.ContextMenu contextMenu = new System.Windows.Forms.ContextMenu();
		System.Windows.Forms.MenuItem menuItem = new System.Windows.Forms.MenuItem();
		menuItem.Index = 2;
		menuItem.Text = "Exit";
		menuItem.Click += MiTrayIconItem_Exit_Click;
		contextMenu.MenuItems.Add(menuItem);
		notifyIcon.ContextMenu = contextMenu;
		Hide();
	}

	private void MiTrayIconItem_Exit_Click(object sender, EventArgs e)
	{
		mainWindow_Closed(null, null);
	}

	public void notifyIcon_DoubleClick(object sender, EventArgs e)
	{
		if (isFirstClickNotifyIcon)
		{
			SizeChange();
			isFirstClickNotifyIcon = false;
		}
		Topmost = true;
		Topmost = false;
		WindowState = WindowState.Normal;
		Visibility = Visibility.Visible;
	}

	private void SizeChange()
	{
		double num = Screen.PrimaryScreen.Bounds.Width;
		double num2 = Screen.PrimaryScreen.Bounds.Height;
		double primaryScreenWidth = SystemParameters.PrimaryScreenWidth;
		double primaryScreenHeight = SystemParameters.PrimaryScreenHeight;
		double num3 = num / primaryScreenWidth;
		double num4 = num2 / primaryScreenHeight;
		double num5 = 740.0 * (num / 1920.0) / num3;
		double num6 = 760.0 * (num / 1920.0) / num3;
		Width = num5;
		Height = num6;
		if (isFirstClickNotifyIcon)
		{
			Left = (primaryScreenWidth - num5) / 2.0;
			Top = (primaryScreenHeight - num6) / 2.0;
			return;
		}
		double num7 = Screen.PrimaryScreen.Bounds.Left;
		double num8 = Screen.PrimaryScreen.Bounds.Top;
		Left = num7 + (primaryScreenWidth - Width) / 2.0;
		Top = num8 + (primaryScreenHeight - Height) / 2.0;
	}

	private void mainWindow_Closed(object sender, EventArgs e)
	{
		try
		{
			notifyIcon.Dispose();
			Close();
			System.Windows.Application.Current.Shutdown();
		}
		catch
		{
		}
		Close();
		System.Windows.Application.Current.Shutdown();
	}

	private void setLED()
	{
		if (ModeIndex == 3)
		{
			if (App.isNewEC)
			{
				bool readSuccess = false;
				byte[] array = NativeNamedPipeClient.WMI2.Get_Data(211, out readSuccess);
				if (readSuccess)
				{
					array[0] = array[0].SetBit(0, value: false);
					array[0] = array[0].SetBit(1, value: false);
					NativeNamedPipeClient.WMI2.Set_Data(211, array);
				}
			}
			else
			{
				bool success = false;
				uint num = WinAndFnChange.MSI_App_Service_ReadMemoryEC(4227860723uL, out success);
				if (success)
				{
					uint num2 = num & 0x7F;
					WinAndFnChange.MSI_App_Service_WriteMemory(4227860723uL, num - num2);
				}
			}
		}
		else if (App.isNewEC)
		{
			bool readSuccess2 = false;
			byte[] array2 = NativeNamedPipeClient.WMI2.Get_Data(211, out readSuccess2);
			if (readSuccess2)
			{
				array2[0] = array2[0].SetBit(0, value: true);
				array2[0] = array2[0].SetBit(1, value: true);
				NativeNamedPipeClient.WMI2.Set_Data(211, array2);
			}
		}
		else
		{
			bool success2 = false;
			uint num3 = WinAndFnChange.MSI_App_Service_ReadMemoryEC(4227860723uL, out success2);
			if (success2)
			{
				uint num4 = num3 & 0x7F;
				WinAndFnChange.MSI_App_Service_WriteMemory(4227860723uL, num3 - num4 + 3);
			}
		}
	}

	private void setSilent()
	{
		if (ModeIndex == 2)
		{
			if (App.isNewEC)
			{
				bool readSuccess = false;
				byte[] array = NativeNamedPipeClient.WMI2.Get_Data(212, out readSuccess);
				if (readSuccess && !array[0].GetBit(4))
				{
					array[0] = array[0].SetBit(4, value: true);
					NativeNamedPipeClient.WMI2.Set_Data(212, array);
				}
			}
			else
			{
				bool success = false;
				uint num = WinAndFnChange.MSI_App_Service_ReadMemoryEC(4227860724uL, out success);
				if (success && (num & 0x10) != 16)
				{
					uint value = num + 16;
					WinAndFnChange.MSI_App_Service_WriteMemory(4227860724uL, value);
				}
			}
		}
		else if (App.isNewEC)
		{
			bool readSuccess2 = false;
			byte[] array2 = NativeNamedPipeClient.WMI2.Get_Data(212, out readSuccess2);
			if (readSuccess2 && array2[0].GetBit(4))
			{
				array2[0] = array2[0].SetBit(4, value: false);
				NativeNamedPipeClient.WMI2.Set_Data(212, array2);
			}
		}
		else
		{
			bool success2 = false;
			uint num2 = WinAndFnChange.MSI_App_Service_ReadMemoryEC(4227860724uL, out success2);
			if (success2 && (num2 & 0x10) == 16)
			{
				uint value2 = num2 - 16;
				WinAndFnChange.MSI_App_Service_WriteMemory(4227860724uL, value2);
			}
		}
	}

	private void StartExecutionThread(string filepath)
	{
		ThreadStart start = () =>
		{
			try
			{
				string directoryName = System.IO.Path.GetDirectoryName(filepath);
				Directory.SetCurrentDirectory(directoryName);
				Process process = new Process();
				process.StartInfo.FileName = filepath;
				process.StartInfo.UseShellExecute = true;
				process.StartInfo.RedirectStandardOutput = false;
				process.EnableRaisingEvents = true;
				process.Start();
			}
			catch (Exception)
			{
			}
		};
		new Thread(start).Start();
	}

	public void ResumeAutomatic()
	{
		Shift_Data.m_bIsResuming = true;
		Shift_Data.InitiateShiftMode(isS3: true);
		Shift_Data.m_bIsResuming = false;
		Shift_Data.IsS3 = true;
		setSilent();
		setLED();
		setShift(Scenario_Index);
	}

	private void setShift(int ShiftMode)
	{
		Shift_Data.CurrentShiftType = (Shift.ShiftType)ShiftMode;
	}

	private void RadioButton_Click(object sender, RoutedEventArgs e)
	{
		System.Windows.Controls.RadioButton radioButton = sender as System.Windows.Controls.RadioButton;
		if (radioButton == null || radioButton.Tag == null)
		{
			return;
		}
		int tag;
		if (!int.TryParse(radioButton.Tag.ToString(), out tag))
		{
			return;
		}
		SelectProfile(tag);
	}

	internal bool ApplyProfileFromCli(CliProfile target)
	{
		applyError = null;
		applyFinished.Reset();
		bool written = SelectProfile(target.Tag);
		if (!applyFinished.Wait(TimeSpan.FromSeconds(25)))
		{
			throw new TimeoutException("Feature Manager did not finish applying " + target.Name + ".");
		}
		if (applyError != null)
		{
			throw new InvalidOperationException("Feature Manager could not apply " + target.Name + ": " + applyError.Message, applyError);
		}
		return written;
	}

	internal void DisposeCli()
	{
		try
		{
			aTimer.Stop();
			aTimer.Dispose();
		}
		catch
		{
		}
	}

	// Both the GUI radio buttons and the CLI call this exact method. The button
	// path differs only in how the tag is obtained from the WPF control.
	private bool SelectProfile(int tag)
	{
		bool flag = NativeNamedPipeClient.ConnectNamedPipeServer(IntPtr.Zero);
		bool written;
		switch (tag)
		{
		case 0:
			ModeIndex = 0;
			written = NativeNamedPipeClient.WriteRegistry(NativeNamedPipeClient.RegistryRoot.LocalMachine, "SOFTWARE\\WOW6432Node\\MSI\\Feature Manager\\Component\\Base Module\\User Scenario", "Mode", "1");
			Scenario_Index = 0;
			break;
		case 1:
			ModeIndex = 1;
			written = NativeNamedPipeClient.WriteRegistry(NativeNamedPipeClient.RegistryRoot.LocalMachine, "SOFTWARE\\WOW6432Node\\MSI\\Feature Manager\\Component\\Base Module\\User Scenario", "Mode", "2");
			Scenario_Index = 2;
			break;
		case 2:
			ModeIndex = 2;
			written = NativeNamedPipeClient.WriteRegistry(NativeNamedPipeClient.RegistryRoot.LocalMachine, "SOFTWARE\\WOW6432Node\\MSI\\Feature Manager\\Component\\Base Module\\User Scenario", "Mode", "3");
			Scenario_Index = 2;
			break;
		case 3:
			ModeIndex = 3;
			written = NativeNamedPipeClient.WriteRegistry(NativeNamedPipeClient.RegistryRoot.LocalMachine, "SOFTWARE\\WOW6432Node\\MSI\\Feature Manager\\Component\\Base Module\\User Scenario", "Mode", "4");
			Scenario_Index = 3;
			break;
		default:
			throw new ArgumentOutOfRangeException("tag");
		}
		aTimer.Start();
		return written;
	}

	private void UxBatteryBtn_Click(object sender, RoutedEventArgs e)
	{
		if (File.Exists(BatteryCalibration_Path))
		{
			StartExecutionThread(BatteryCalibration_Path);
		}
	}

	private void UxKLMBtn_Click(object sender, RoutedEventArgs e)
	{
		if (File.Exists(KLM_Path))
		{
			StartExecutionThread(KLM_Path);
		}
	}

	private void UxFanBtn_Click(object sender, RoutedEventArgs e)
	{
		Fan fan = new Fan(isSupportGPU_OC);
		fan.ShowDialog();
		Focus();
		aTimer.Stop();
		aTimer.Start();
	}

	public static string getGeneralReg(string Key)
	{
		string result = "";
		try
		{
			result = Registry.GetValue(RegGeneral_Get, Key, "").ToString();
		}
		catch
		{
		}
		return result;
	}

	public bool SetBatteryMaster(int SelectIndex)
	{
		bool readSuccess = false;
		byte[] array = NativeNamedPipeClient.WMI2.Get_Data(215, out readSuccess);
		if (readSuccess)
		{
			if (array[0].GetBit(7))
			{
				switch (SelectIndex)
				{
				case 2:
					array[0] = array[0].SetBit(7, value: true);
					array[0] = array[0].SetBit(6, value: true);
					array[0] = array[0].SetBit(5, value: true);
					array[0] = array[0].SetBit(4, value: false);
					array[0] = array[0].SetBit(3, value: false);
					array[0] = array[0].SetBit(2, value: true);
					array[0] = array[0].SetBit(1, value: false);
					array[0] = array[0].SetBit(0, value: false);
					break;
				case 1:
					array[0] = array[0].SetBit(7, value: true);
					array[0] = array[0].SetBit(6, value: true);
					array[0] = array[0].SetBit(5, value: false);
					array[0] = array[0].SetBit(4, value: true);
					array[0] = array[0].SetBit(3, value: false);
					array[0] = array[0].SetBit(2, value: false);
					array[0] = array[0].SetBit(1, value: false);
					array[0] = array[0].SetBit(0, value: false);
					break;
				case 0:
					array[0] = array[0].SetBit(7, value: true);
					array[0] = array[0].SetBit(6, value: false);
					array[0] = array[0].SetBit(5, value: true);
					array[0] = array[0].SetBit(4, value: true);
					array[0] = array[0].SetBit(3, value: true);
					array[0] = array[0].SetBit(2, value: true);
					array[0] = array[0].SetBit(1, value: false);
					array[0] = array[0].SetBit(0, value: false);
					break;
				}
			}
			NativeNamedPipeClient.WMI2.Set_Data(215, array);
		}
		return readSuccess;
	}

	private void UxTopBtn_Click(object sender, RoutedEventArgs e)
	{
		bool flag = NativeNamedPipeClient.ConnectNamedPipeServer(IntPtr.Zero);
		bool flag2 = NativeNamedPipeClient.WriteRegistry(NativeNamedPipeClient.RegistryRoot.LocalMachine, "SOFTWARE\\WOW6432Node\\MSI\\Feature Manager\\Component\\Base Module\\User Scenario", "CrosshairChange", "3");
	}

	private void UxRefreshBtn_Click(object sender, RoutedEventArgs e)
	{
		if (!isRsetCrosshaire)
		{
			bool flag = NativeNamedPipeClient.WriteRegistry(NativeNamedPipeClient.RegistryRoot.LocalMachine, "SOFTWARE\\WOW6432Node\\MSI\\Feature Manager\\Component\\Base Module\\User Scenario", "CenterRun", "1");
			isRsetCrosshaire = true;
			Process[] processesByName = Process.GetProcessesByName("MSI_Crosshair");
			foreach (Process process in processesByName)
			{
				process.Kill();
			}
			SpinWait.SpinUntil(() => false, 600);
			int processID = -1;
			bool runSuccess = false;
			string fileName = System.Windows.Forms.Application.StartupPath + "\\MSI_Crosshair.exe";
			ProcessStartInfo processStartInfo = new ProcessStartInfo();
			processStartInfo.FileName = fileName;
			processStartInfo.Arguments = "/disable";
			string text = NativeNamedPipeClient.RunExecutableByService(processStartInfo, out processID, out runSuccess);
			isRsetCrosshaire = false;
		}
	}

	private void UxLeftBtn_Click(object sender, RoutedEventArgs e)
	{
		bool flag = NativeNamedPipeClient.ConnectNamedPipeServer(IntPtr.Zero);
		bool flag2 = NativeNamedPipeClient.WriteRegistry(NativeNamedPipeClient.RegistryRoot.LocalMachine, "SOFTWARE\\WOW6432Node\\MSI\\Feature Manager\\Component\\Base Module\\User Scenario", "CrosshairChange", "2");
	}

	private void UxRightBtn_Click(object sender, RoutedEventArgs e)
	{
		bool flag = NativeNamedPipeClient.ConnectNamedPipeServer(IntPtr.Zero);
		bool flag2 = NativeNamedPipeClient.WriteRegistry(NativeNamedPipeClient.RegistryRoot.LocalMachine, "SOFTWARE\\WOW6432Node\\MSI\\Feature Manager\\Component\\Base Module\\User Scenario", "CrosshairChange", "4");
	}

	private void UxDownBtn_Click(object sender, RoutedEventArgs e)
	{
		bool flag = NativeNamedPipeClient.ConnectNamedPipeServer(IntPtr.Zero);
		bool flag2 = NativeNamedPipeClient.WriteRegistry(NativeNamedPipeClient.RegistryRoot.LocalMachine, "SOFTWARE\\WOW6432Node\\MSI\\Feature Manager\\Component\\Base Module\\User Scenario", "CrosshairChange", "5");
	}

	private void UxMoveCB_Click(object sender, RoutedEventArgs e)
	{
		System.Windows.Controls.CheckBox checkBox = sender as System.Windows.Controls.CheckBox;
		bool flag = NativeNamedPipeClient.ConnectNamedPipeServer(IntPtr.Zero);
		bool readSuccess = false;
		string text = NativeNamedPipeClient.ReadRegistry(NativeNamedPipeClient.RegistryRoot.LocalMachine, "SOFTWARE\\WOW6432Node\\MSI\\Feature Manager\\Component\\Base Module\\User Scenario", "CrosshairMove", out readSuccess);
		bool flag2;
		if (text != "1")
		{
			flag2 = NativeNamedPipeClient.WriteRegistry(NativeNamedPipeClient.RegistryRoot.LocalMachine, "SOFTWARE\\WOW6432Node\\MSI\\Feature Manager\\Component\\Base Module\\User Scenario", "CrosshairMove", "1");
		}
		else
		{
			flag2 = NativeNamedPipeClient.WriteRegistry(NativeNamedPipeClient.RegistryRoot.LocalMachine, "SOFTWARE\\WOW6432Node\\MSI\\Feature Manager\\Component\\Base Module\\User Scenario", "CrosshairMove", "0");
		}
		flag2 = NativeNamedPipeClient.WriteRegistry(NativeNamedPipeClient.RegistryRoot.LocalMachine, "SOFTWARE\\WOW6432Node\\MSI\\Feature Manager\\Component\\Base Module\\User Scenario", "CrosshairChange", "1");
	}

	private void UxMoveCB_Initialized(object sender, EventArgs e)
	{
		System.Windows.Controls.CheckBox checkBox = sender as System.Windows.Controls.CheckBox;
		int num = -1;
		try
		{
			num = int.Parse(Registry.GetValue("HKEY_LOCAL_MACHINE\\SOFTWARE\\WOW6432Node\\MSI\\Feature Manager\\Component\\Base Module\\User Scenario", "CrosshairMove", "-1").ToString(), CultureInfo.InvariantCulture);
		}
		catch
		{
			num = -1;
		}
		if (num == -1)
		{
			try
			{
				bool flag = NativeNamedPipeClient.ConnectNamedPipeServer(IntPtr.Zero);
				bool flag2 = NativeNamedPipeClient.WriteRegistry(NativeNamedPipeClient.RegistryRoot.LocalMachine, "SOFTWARE\\WOW6432Node\\MSI\\Feature Manager\\Component\\Base Module\\User Scenario", "CrosshairMove", "1");
			}
			catch
			{
			}
			num = 0;
		}
		if (num == 1)
		{
			checkBox.IsChecked = true;
		}
		else
		{
			checkBox.IsChecked = false;
		}
	}

	private void UxColorWP_Initialized(object sender, EventArgs e)
	{
		WrapPanel wrapPanel = sender as WrapPanel;
		int num = -1;
		try
		{
			num = int.Parse(Registry.GetValue("HKEY_LOCAL_MACHINE\\SOFTWARE\\WOW6432Node\\MSI\\Feature Manager\\Component\\Base Module\\User Scenario", "CrosshairColor", "0").ToString(), CultureInfo.InvariantCulture);
		}
		catch
		{
			num = -1;
		}
		if (num == -1)
		{
			try
			{
				bool flag = NativeNamedPipeClient.ConnectNamedPipeServer(IntPtr.Zero);
				bool flag2 = NativeNamedPipeClient.WriteRegistry(NativeNamedPipeClient.RegistryRoot.LocalMachine, "SOFTWARE\\WOW6432Node\\MSI\\Feature Manager\\\\Component\\\\Base Module\\\\User Scenario", "CrosshairColor", "1");
			}
			catch
			{
			}
			num = 1;
		}
		foreach (System.Windows.Controls.RadioButton child in wrapPanel.Children)
		{
			if (child.Tag.ToString() == num.ToString())
			{
				child.IsChecked = true;
			}
			child.Click += Radio_Click;
		}
	}

	private void Radio_Click(object sender, RoutedEventArgs e)
	{
		System.Windows.Controls.RadioButton radioButton = sender as System.Windows.Controls.RadioButton;
		try
		{
			bool flag = NativeNamedPipeClient.ConnectNamedPipeServer(IntPtr.Zero);
			bool flag2 = NativeNamedPipeClient.WriteRegistry(NativeNamedPipeClient.RegistryRoot.LocalMachine, "SOFTWARE\\WOW6432Node\\MSI\\Feature Manager\\\\Component\\\\Base Module\\\\User Scenario", "CrosshairColor", radioButton.Tag.ToString());
			flag2 = NativeNamedPipeClient.WriteRegistry(NativeNamedPipeClient.RegistryRoot.LocalMachine, "SOFTWARE\\WOW6432Node\\MSI\\Feature Manager\\\\Component\\\\Base Module\\\\User Scenario", "CrosshairChange", "1");
		}
		catch
		{
		}
	}

	private void CheckBox_Click(object sender, RoutedEventArgs e)
	{
		FnKeyWin fnKeyWin = new FnKeyWin();
		fnKeyWin.CheckLocation(uxSwtichCB.IsChecked == true);
		fnKeyWin.ShowDialog();
		if (fnKeyWin.user_OK)
		{
			if (uxSwtichCB.IsChecked == true)
			{
				bool flag = NativeNamedPipeClient.WriteRegistry(NativeNamedPipeClient.RegistryRoot.LocalMachine, "SOFTWARE\\WOW6432Node\\MSI\\Feature Manager\\Component\\Base Module\\User Scenario", "FW_WinFn", "1");
			}
			else
			{
				bool flag2 = NativeNamedPipeClient.WriteRegistry(NativeNamedPipeClient.RegistryRoot.LocalMachine, "SOFTWARE\\WOW6432Node\\MSI\\Feature Manager\\Component\\Base Module\\User Scenario", "FW_WinFn", "0");
			}
		}
		else
		{
			uxSwtichCB.IsChecked = !uxSwtichCB.IsChecked;
		}
	}

	private void UxWinKeyCB_Click(object sender, RoutedEventArgs e)
	{
		if (uxWinKeyCB.IsChecked == true)
		{
			bool flag = NativeNamedPipeClient.WriteRegistry(NativeNamedPipeClient.RegistryRoot.LocalMachine, "SOFTWARE\\WOW6432Node\\MSI\\Feature Manager\\Component\\Base Module\\User Scenario", "FW_WinKey", "1");
		}
		else
		{
			bool flag2 = NativeNamedPipeClient.WriteRegistry(NativeNamedPipeClient.RegistryRoot.LocalMachine, "SOFTWARE\\WOW6432Node\\MSI\\Feature Manager\\Component\\Base Module\\User Scenario", "FW_WinKey", "0");
		}
	}

	private void UxCDcb_Checked(object sender, RoutedEventArgs e)
	{
		int processID = -1;
		bool runSuccess = false;
		string fileName = System.Windows.Forms.Application.StartupPath + "\\MSI_Crosshair.exe";
		ProcessStartInfo processStartInfo = new ProcessStartInfo();
		processStartInfo.FileName = fileName;
		processStartInfo.Arguments = "/disable";
		string text = NativeNamedPipeClient.RunExecutableByService(processStartInfo, out processID, out runSuccess);
	}

	private void UxCDcb_Unchecked(object sender, RoutedEventArgs e)
	{
		Process[] processesByName = Process.GetProcessesByName("MSI_Crosshair");
		foreach (Process process in processesByName)
		{
			try
			{
				process.Kill();
			}
			catch
			{
			}
		}
	}

	private void Button_Click(object sender, RoutedEventArgs e)
	{
		runCleanmgr();
	}

	private void runCleanmgr()
	{
		ProcessStartInfo processStartInfo = new ProcessStartInfo();
		processStartInfo.FileName = "c:\\windows\\SYSTEM32\\cleanmgr.exe ";
		NativeNamedPipeClient.RunExecutableByInvoker(processStartInfo, out var _);
	}

	private void Button_Click_1(object sender, RoutedEventArgs e)
	{
		if (!freeMemory_bw.IsBusy)
		{
			freeMemory_bw.RunWorkerAsync();
		}
	}

	private void freeMemory_bw_DoWork(object sender, DoWorkEventArgs e)
	{
		ReleaseMemory();
	}

	public void ReleaseMemory()
	{
		GC.Collect();
		GC.WaitForFullGCComplete();
		float num = 0f;
		float num2 = 0f;
		Process[] processes = Process.GetProcesses();
		Process[] array = processes;
		foreach (Process process in array)
		{
			num += (float)process.WorkingSet64;
			try
			{
				EmptyWorkingSet(process.Handle);
			}
			catch
			{
			}
		}
		processes = Process.GetProcesses();
		Process[] array2 = processes;
		foreach (Process process2 in array2)
		{
			num2 += (float)process2.WorkingSet64;
		}
		num = num / 1000f / 1000f;
		num2 = num2 / 1000f / 1000f;
		FreeMemory_string = (int)Math.Abs(num - num2) + "MB";
		freeMemory_bw.CancelAsync();
	}

	private void FreeMemory_bw_RunWorkerCompleted(object sender, RunWorkerCompletedEventArgs e)
	{
		sb.Begin();
	}

	private void UxCDcb_Click(object sender, RoutedEventArgs e)
	{
		bool flag = NativeNamedPipeClient.WriteRegistry(NativeNamedPipeClient.RegistryRoot.LocalMachine, "SOFTWARE\\WOW6432Node\\MSI\\Feature Manager\\Component\\Base Module\\User Scenario", "CenterRun", "0");
		aTimer_Crosshair.Stop();
		aTimer_Crosshair.Start();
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
}
