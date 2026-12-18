using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Management;
using System.Net.NetworkInformation;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using MSIWMIACPI2;
using Microsoft.Win32.SafeHandles;
using Monitor.Hardware;
using NamedPipeClientLib;

namespace API_Dynamic;

public class PerformanceMonitor
{
	public struct StrtAMDGPUInfos
	{
		public int AMDActiveGPUClock;

		public int AMDActiveGPUUsage;

		public int AMDActiveMemoryClock;

		public int AMDActiveGPUTemperature;

		public int AMDActiveGPUVoltage;

		[MarshalAs(UnmanagedType.ByValTStr, SizeConst = 256)]
		public string AMDIGPUVBiosName;

		[MarshalAs(UnmanagedType.ByValTStr, SizeConst = 256)]
		public string AMDIGPUVBiosVersion;
	}

	private struct STORAGE_PROPERTY_QUERY
	{
		public uint PropertyId;

		public uint QueryType;

		[MarshalAs(UnmanagedType.ByValArray, SizeConst = 1)]
		public byte[] AdditionalParameters;
	}

	private struct DEVICE_SEEK_PENALTY_DESCRIPTOR
	{
		public uint Version;

		public uint Size;

		[MarshalAs(UnmanagedType.U1)]
		public bool IncursSeekPenalty;
	}

	private StrtAMDGPUInfos infos = default;

	internal static Define_GPU_Data GPU_Data;

	private ManagementObjectSearcher Searcher_MSI_CPU;

	private ManagementObjectSearcher Searcher_MSI_VGA;

	private ManagementObjectSearcher Searcher_MSI_AP;

	private ManagementObjectSearcher Searcher_MSI_Battery;

	private ManagementObjectSearcher Searcher_MSI_Power;

	private ManagementObjectSearcher searcher_cpu_PerfOS;

	private ManagementObjectSearcher searcherDisk;

	private ManagementObjectSearcher Searcher_Win32_PowerPlan;

	private ManagementObjectSearcher CPU_searcher;

	private ManagementObjectSearcher Searcher_Win32_DisplayConfig;

	private string m_sBuiltInGraphicDisplay = "N/A";

	private const string CategoryName_CPU = "Processor";

	private const string CounterName_CPU = "% Processor Time";

	private const string NewCategoryName_CPU = "Processor Information";

	private const string NewCounterName_CPU = "% Processor Utility";

	private const string InstanceName_CPU = "_Total";

	private PerformanceCounter cpuPerformanceCounter;

	private const string CategoryName_Memory = "Memory";

	private const string CounterName_Memory = "Available MBytes";

	private PerformanceCounter MemoryPerformanceCounter;

	private int m_iTotalMemoryInMB = 0;

	public int TotalMemoryInMB;

	public bool isInit = false;

	private const string CategoryName_Network = "Network Interface";

	private const string CounterName_Network_Total = "Bytes Total/sec";

	private PerformanceCounterCategory m_PerformanceCounterCategory;

	private List<PerformanceCounter> ListNetTotalPerformanceCounter_LAN = new List<PerformanceCounter>();

	private List<PerformanceCounter> ListNetTotalPerformanceCounter_WIFI = new List<PerformanceCounter>();

	private NetworkInterface[] NICs = NetworkInterface.GetAllNetworkInterfaces();

	private List<NetworkInterface> ListNicEthernet = new List<NetworkInterface>();

	private List<NetworkInterface> ListNicWireless = new List<NetworkInterface>();

	private const string CategoryName_LogicalDisk = "LogicalDisk";

	private PerformanceCounter LogicalDiskPerformanceCounter;

	private Computer m_computer;

	private const double ADAPTER_WATT = 19.5;

	private double value = 0.0;

	private double tmpValue = 0.0;

	private int nValue = 0;

	private int nItem = 0;

	private bool isVortex = true;

	private bool _isUsingCelsiusDegree = true;

	private bool isConnectedToApService;

	private Define_MonitoringData _monitoringData = new Define_MonitoringData();

	private SupportDetailData _supportDatailData = new SupportDetailData();

	private Ex_MonitoringData _exmonitoringData = new Ex_MonitoringData();

	private DefineEx_MonitoringData _exMonitorigData = new DefineEx_MonitoringData();

	private int _kb_Led;

	private int _fanCount;

	private int _cpuUsage;

	private int _gpuUsage;

	private int _diskLoading;

	private int _memoryUsage;

	private int _batteryLifePercent;

	private string _powerPlanName = "N/A";

	private string _powerConsumption = "N/A";

	private string _cpuFanSpeed = "N/A";

	private string _gpuFanSpeed = "N/A";

	private string _FanSpeed3 = "N/A";

	private string _FanSpeed4 = "N/A";

	private int _cpuTemperature_int = 0;

	private int _gpuTemperature_int = 0;

	private string _cpuTemperature = "N/A";

	private string _gpuTemperature = "N/A";

	private int _ethernetTraffic;

	private int _wifiTraffic;

	private string _cpuClock = "N/A";

	private string _cpuVClock = "N/A";

	private string cpu_Name = "";

	private string nv_Card_Name = "";

	private List<Disk_Info> userDisk_info;

	private WmiAcpiLib2 _wmiAcpiLib2 = new WmiAcpiLib2();

	public bool isIntel = true;

	public bool isini = false;

	private double ssd_available = 0.0;

	private double hdd_available = 0.0;

	private int ssd_percentage = 0;

	private int hdd_percentage = 0;

	private const uint FILE_SHARE_READ = 1u;

	private const uint FILE_SHARE_WRITE = 2u;

	private const uint OPEN_EXISTING = 3u;

	private const uint FILE_ATTRIBUTE_NORMAL = 128u;

	private const uint FILE_DEVICE_MASS_STORAGE = 45u;

	private const uint IOCTL_STORAGE_BASE = 45u;

	private const uint METHOD_BUFFERED = 0u;

	private const uint FILE_ANY_ACCESS = 0u;

	private const uint StorageDeviceSeekPenaltyProperty = 7u;

	private const uint PropertyStandardQuery = 0u;

	private string gPU_Core = "N/A";

	private string gPU_VRAM = "N/A";

	public int ITotalMemoryInMB
	{
		get
		{
			return m_iTotalMemoryInMB;
		}
		set
		{
			m_iTotalMemoryInMB = value / 1024 + 1;
			_monitoringData.TotalMemoryInMB = m_iTotalMemoryInMB;
			TotalMemoryInMB = _monitoringData.TotalMemoryInMB;
			m_iTotalMemoryInMB = value;
		}
	}

	public bool IsUsingCelsiusDegree
	{
		get
		{
			return _isUsingCelsiusDegree;
		}
		set
		{
			_isUsingCelsiusDegree = value;
		}
	}

	public int KB_Led
	{
		get
		{
			return _kb_Led;
		}
		set
		{
			_kb_Led = value;
			_exmonitoringData.KB_Led = value;
		}
	}

	public int FanCount
	{
		get
		{
			return _fanCount;
		}
		set
		{
			_fanCount = value;
			_exmonitoringData.FanCount = value;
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
			_monitoringData.CpuUsage = value;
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
			_monitoringData.GpuUsage = value;
		}
	}

	public string GPU_Core
	{
		get
		{
			return gPU_Core;
		}
		set
		{
			gPU_Core = value;
			_monitoringData.GpuClock = value;
		}
	}

	public string GPU_VRAM
	{
		get
		{
			return gPU_VRAM;
		}
		set
		{
			gPU_VRAM = value;
			_monitoringData.GpuVRAM = value;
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
			_monitoringData.DiskLoading = value;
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
			_monitoringData.MemoryUsage = value;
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
			_monitoringData.BatteryLifePercent = value;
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
			_monitoringData.PowerPlanName = value;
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
			_monitoringData.PowerConsumption = value;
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
			_monitoringData.CpuFanSpeed = value;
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
			_monitoringData.GpuFanSpeed = value;
		}
	}

	public string Fan_FanSpeed3
	{
		get
		{
			return _FanSpeed3;
		}
		set
		{
			_FanSpeed3 = value;
			_monitoringData.GpuFanSpeed3 = value;
		}
	}

	public string Fan_FanSpeed4
	{
		get
		{
			return _FanSpeed4;
		}
		set
		{
			_FanSpeed4 = value;
			_monitoringData.GpuFanSpeed4 = value;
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
			_monitoringData.CpuTemperature_int = value;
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
			_monitoringData.GpuTemperature_int = value;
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
			_monitoringData.CpuTemperature = value;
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
			_monitoringData.GpuTemperature = value;
		}
	}

	public int EthernetTraffic
	{
		get
		{
			return _ethernetTraffic;
		}
		set
		{
			_ethernetTraffic = value;
			_monitoringData.EthernetTraffic = value;
		}
	}

	public int WifiTraffic
	{
		get
		{
			return _wifiTraffic;
		}
		set
		{
			_wifiTraffic = value;
			_monitoringData.WifiTraffic = value;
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
			_monitoringData.CpuClock = value;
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
			_monitoringData.CpuVClock = value;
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
			_monitoringData.CPU_Name = value;
		}
	}

	public string Nv_Card_Name
	{
		get
		{
			return nv_Card_Name;
		}
		set
		{
			nv_Card_Name = value;
			_monitoringData.GPU_Name = value;
		}
	}

	internal List<Disk_Info> UserDisk_info
	{
		get
		{
			return userDisk_info;
		}
		set
		{
			userDisk_info = value;
			_monitoringData.UserDiskInfoList = value;
		}
	}

	public double Ssd_available
	{
		get
		{
			return ssd_available;
		}
		set
		{
			ssd_available = value;
		}
	}

	public double Hdd_available
	{
		get
		{
			return hdd_available;
		}
		set
		{
			hdd_available = value;
		}
	}

	public int Ssd_percentage
	{
		get
		{
			return ssd_percentage;
		}
		set
		{
			ssd_percentage = value;
		}
	}

	public int Hdd_percentage
	{
		get
		{
			return hdd_percentage;
		}
		set
		{
			hdd_percentage = value;
		}
	}

	[DllImport("AInf.dll", CallingConvention = CallingConvention.Cdecl)]
	private static extern int AMDGetGPUClock();

	[DllImport("AInf.dll", CallingConvention = CallingConvention.Cdecl)]
	public static extern int AMDGetGPUInfos([MarshalAs(UnmanagedType.Struct)] ref StrtAMDGPUInfos amdGPUInfos);

	[DllImport("AInf.dll", CallingConvention = CallingConvention.Cdecl)]
	private static extern void AMDRelease();

	public void DoInit()
	{
		isConnectedToApService = NativeNamedPipeClient.ConnectNamedPipeServer(IntPtr.Zero);
		if (UserDisk_info == null || UserDisk_info.Count == 0)
		{
			GetSSDFreepercent();
		}
		if (!isIntel)
		{
			AMDGetGPUInfos(ref infos);
			int num = 0;
			ManagementObjectSearcher managementObjectSearcher = new ManagementObjectSearcher("select * from Win32_VideoController");
			bool flag = false;
			string text = "";
			foreach (ManagementObject item in managementObjectSearcher.Get())
			{
				num++;
				try
				{
					nv_Card_Name = item["Name"].ToString();
					if (!flag)
					{
						flag = true;
						text = nv_Card_Name;
					}
					if (nv_Card_Name.IndexOf("radeon", StringComparison.InvariantCultureIgnoreCase) >= 0)
					{
						text = nv_Card_Name;
						num++;
					}
					if (nv_Card_Name.IndexOf("nvidia", StringComparison.InvariantCultureIgnoreCase) >= 0)
					{
						text = (Nv_Card_Name = nv_Card_Name);
						break;
					}
				}
				catch
				{
				}
			}
			Nv_Card_Name = text;
		}
		else
		{
			Get_NV_Card();
		}
		isini = true;
		_supportDatailData.IsSupportCPU = 0;
		_supportDatailData.FanCount = 2;
		CPU_Name = "";
		Searcher_MSI_CPU = new ManagementObjectSearcher("root\\WMI", "SELECT CPU FROM MSI_CPU");
		Searcher_MSI_VGA = new ManagementObjectSearcher("root\\WMI", "SELECT VGA FROM MSI_VGA");
		Searcher_MSI_AP = new ManagementObjectSearcher("root\\WMI", "SELECT AP FROM MSI_AP");
		Searcher_Win32_PowerPlan = new ManagementObjectSearcher("root\\CIMV2\\power", "SELECT * FROM Win32_PowerPlan");
		CPU_searcher = new ManagementObjectSearcher("root\\CIMV2", "SELECT * FROM Win32_Processor");
		searcher_cpu_PerfOS = new ManagementObjectSearcher("select * from Win32_PerfFormattedData_PerfOS_Processor WHERE Name=\"_Total\"");
		Searcher_Win32_DisplayConfig = new ManagementObjectSearcher("root\\CIMV2", "SELECT * FROM Win32_DisplayConfiguration");
		bool flag2 = true;
		isVortex = false;
		try
		{
			foreach (ManagementObject item2 in Searcher_Win32_DisplayConfig.Get())
			{
				m_sBuiltInGraphicDisplay = item2["Caption"].ToString();
			}
		}
		catch (ManagementException ex)
		{
			Console.WriteLine("search WMI for built-in graphic card: " + ex.Message);
		}
		if (!m_sBuiltInGraphicDisplay.Equals("N/A"))
		{
			m_sBuiltInGraphicDisplay = m_sBuiltInGraphicDisplay.Replace("Intel(R)", "");
			string[] array = m_sBuiltInGraphicDisplay.Split(' ');
			if (array != null && array.Length != 0 && !array[array.Length - 1].Equals("Graphics", StringComparison.OrdinalIgnoreCase))
			{
				m_sBuiltInGraphicDisplay = m_sBuiltInGraphicDisplay.Replace("Graphics", "");
			}
		}
		try
		{
			cpuPerformanceCounter = new PerformanceCounter("Processor Information", "% Processor Utility", "_Total");
		}
		catch
		{
			cpuPerformanceCounter = new PerformanceCounter("Processor", "% Processor Time", "_Total");
		}
		try
		{
			MemoryPerformanceCounter = new PerformanceCounter("Memory", "Available MBytes");
			m_PerformanceCounterCategory = new PerformanceCounterCategory("Network Interface");
			LogicalDiskPerformanceCounter = new PerformanceCounter("LogicalDisk", "% Disk Time", "_Total");
		}
		catch (Exception)
		{
			rebuildPerformanceCounter();
		}
		GetAllNIC();
		NetworkChange.NetworkAddressChanged += NetworkChange_NetworkAddressChanged;
		ObjectQuery query = new ObjectQuery("SELECT * FROM Win32_OperatingSystem");
		ManagementObjectSearcher managementObjectSearcher2 = new ManagementObjectSearcher(query);
		ManagementObjectCollection managementObjectCollection = managementObjectSearcher2.Get();
		foreach (ManagementObject item3 in managementObjectCollection)
		{
			ITotalMemoryInMB = Convert.ToInt32(item3["TotalVisibleMemorySize"].ToString()) / 1024;
		}
		m_computer = new Computer
		{
			GPUEnabled = true
		};
		m_computer.Open();
	}

	public void Get_NV_Card()
	{
		int num = 0;
		int num2 = 0;
		_supportDatailData.IsSupportGPU = 0;
		ManagementObjectSearcher managementObjectSearcher = new ManagementObjectSearcher("select * from Win32_VideoController");
		int num3 = 0;
		bool flag = false;
		string text = "";
		foreach (ManagementObject item in managementObjectSearcher.Get())
		{
			num++;
			try
			{
				nv_Card_Name = item["Name"].ToString();
				if (!flag)
				{
					flag = true;
					text = nv_Card_Name;
				}
				if (nv_Card_Name.IndexOf("nvidia", StringComparison.InvariantCultureIgnoreCase) >= 0)
				{
					text = nv_Card_Name;
					num++;
				}
				if (GPU_Data == null)
				{
					continue;
				}
				int count = GPU_Data.List_GPU_Data.Count;
				for (int i = 0; i < count; i++)
				{
					if (nv_Card_Name.IndexOf(GPU_Data.List_GPU_Data[i].Name, StringComparison.InvariantCultureIgnoreCase) >= 0)
					{
						_supportDatailData.IsSupportGPU = 1;
						num3++;
						text = nv_Card_Name;
					}
				}
			}
			catch
			{
			}
		}
		if (num3 > 1)
		{
			Nv_Card_Name = text + " SLI";
		}
		else
		{
			Nv_Card_Name = text;
		}
	}

	public void GetSSDFreepercent()
	{
		userDisk_info = new List<Disk_Info>();
		searcherDisk = new ManagementObjectSearcher("root\\CIMV2", "SELECT * FROM Win32_DiskDrive");
		try
		{
			foreach (ManagementObject item in searcherDisk.Get())
			{
				if (!(item["InterfaceType"].ToString() != "USB"))
				{
					continue;
				}
				Disk_Info disk_Info = new Disk_Info();
				disk_Info.IsSSD = HasNoSeekPenalty(item["Name"].ToString());
				disk_Info.DiskSize = Math.Round(Convert.ToDouble(item["Size"]) / 1073741824.0, 2);
				bool flag = false;
				if (disk_Info.IsSSD && disk_Info.DiskSize < 50.0)
				{
					flag = true;
				}
				if (flag)
				{
					continue;
				}
				disk_Info.DiskSize = 0.0;
				foreach (ManagementObject item2 in item.GetRelated("Win32_DiskPartition"))
				{
					bool flag2 = true;
					foreach (ManagementBaseObject item3 in item2.GetRelated("Win32_LogicalDisk"))
					{
						flag2 = false;
						disk_Info.DiskSize += Math.Round(Convert.ToDouble(item3["Size"]) / 1073741824.0, 2);
						disk_Info.Available += Math.Round(Convert.ToDouble(item3["FreeSpace"]) / 1073741824.0, 2);
					}
					if (flag2)
					{
						disk_Info.Available += Math.Round(Convert.ToDouble(item2["Size"]) / 1073741824.0, 2);
						disk_Info.DiskSize += Math.Round(Convert.ToDouble(item2["Size"]) / 1073741824.0, 2);
					}
				}
				disk_Info.Disk_Name = item["Model"].ToString();
				disk_Info.Warn = Math.Round(disk_Info.Available * 100.0 / disk_Info.DiskSize, 2) < 25.0;
				UserDisk_info.Add(disk_Info);
				_monitoringData.UserDiskInfoList.Add(disk_Info);
			}
		}
		catch
		{
		}
	}

	[DllImport("kernel32.dll", ExactSpelling = true, SetLastError = true)]
	private static extern SafeFileHandle CreateFileW([MarshalAs(UnmanagedType.LPWStr)] string lpFileName, uint dwDesiredAccess, uint dwShareMode, IntPtr lpSecurityAttributes, uint dwCreationDisposition, uint dwFlagsAndAttributes, IntPtr hTemplateFile);

	private static uint CTL_CODE(uint DeviceType, uint Function, uint Method, uint Access)
	{
		return (DeviceType << 16) | (Access << 14) | (Function << 2) | Method;
	}

	[DllImport("kernel32.dll", ExactSpelling = true, SetLastError = true)]
	[return: MarshalAs(UnmanagedType.Bool)]
	private static extern bool DeviceIoControl(SafeFileHandle hDevice, uint dwIoControlCode, ref STORAGE_PROPERTY_QUERY lpInBuffer, uint nInBufferSize, ref DEVICE_SEEK_PENALTY_DESCRIPTOR lpOutBuffer, uint nOutBufferSize, ref uint lpBytesReturned, IntPtr lpOverlapped);

	[DllImport("kernel32", SetLastError = true)]
	private static extern bool CloseHandle(SafeFileHandle hDevice);

	private static bool HasNoSeekPenalty(string sDrive)
	{
		bool result = false;
		try
		{
			SafeFileHandle safeFileHandle = CreateFileW(sDrive, 0u, 3u, IntPtr.Zero, 3u, 128u, IntPtr.Zero);
			uint dwIoControlCode = CTL_CODE(45u, 1280u, 0u, 0u);
			STORAGE_PROPERTY_QUERY lpInBuffer = new STORAGE_PROPERTY_QUERY
			{
				PropertyId = 7u,
				QueryType = 0u
			};
			DEVICE_SEEK_PENALTY_DESCRIPTOR lpOutBuffer = default;
			uint lpBytesReturned = 0u;
			bool flag = DeviceIoControl(safeFileHandle, dwIoControlCode, ref lpInBuffer, (uint)Marshal.SizeOf(lpInBuffer), ref lpOutBuffer, (uint)Marshal.SizeOf(lpOutBuffer), ref lpBytesReturned, IntPtr.Zero);
			CloseHandle(safeFileHandle);
			if (!lpOutBuffer.IncursSeekPenalty)
			{
				result = true;
			}
			safeFileHandle.Close();
			safeFileHandle.Dispose();
		}
		catch
		{
		}
		return result;
	}

	~PerformanceMonitor()
	{
		if (m_computer != null)
		{
			m_computer.Close();
		}
	}

	private void rebuildPerformanceCounter()
	{
		Process process = new Process();
		ProcessStartInfo processStartInfo = new ProcessStartInfo();
		processStartInfo.CreateNoWindow = true;
		processStartInfo.FileName = "cmd.exe";
		processStartInfo.RedirectStandardInput = true;
		processStartInfo.UseShellExecute = false;
		process.StartInfo = processStartInfo;
		process.Start();
		StreamWriter standardInput = process.StandardInput;
		if (standardInput.BaseStream.CanWrite)
		{
			standardInput.WriteLine("cd\\windows\\system32");
			standardInput.WriteLine("lodctr /R");
		}
		standardInput.Close();
		process.WaitForExit();
		process.Close();
	}

	public void UpdateAll()
	{
		int num = 0;
		int num2 = 0;
		int num3 = 0;
		if (_wmiAcpiLib2.WmiMajorVersion >= 2)
		{
			WmiAcpiLib2.InvokeResults invokeResults = _wmiAcpiLib2.InvokeWmiMethod(WmiAcpiLib2.Methods.Get_Temperature, 0, new byte[3]);
			if (invokeResults.InvokeMethodResult && invokeResults.Flag > 0)
			{
				num = invokeResults.Data[0];
				num2 = invokeResults.Data[1];
				num3 = invokeResults.Data[2];
			}
		}
		CpuUsage = GetCpuUsage();
		if (isInit)
		{
			GpuUsage = 0;
			if (nv_Card_Name.IndexOf("nvidia", StringComparison.InvariantCultureIgnoreCase) >= 0)
			{
				GpuUsage = GetGpuUsage(ref gPU_Core, ref gPU_VRAM);
				GPU_Core = gPU_Core;
				GPU_VRAM = gPU_VRAM;
				if (_wmiAcpiLib2.WmiMajorVersion >= 2)
				{
					if (num2 == 255 || num2 == 0)
					{
						GpuTemperature_int = 0;
						GpuTemperature = "N/A";
					}
					else
					{
						GpuTemperature_int = num2;
						GpuTemperature = ConvertToCurrentTemperatureUnit(GpuTemperature_int, IsUsingCelsiusDegree);
					}
				}
				else
				{
					GpuTemperature = GetGpuTemperature(IsUsingCelsiusDegree);
				}
			}
		}
		else
		{
			GpuUsage = GetGpuUsage(ref gPU_Core, ref gPU_VRAM);
			GPU_Core = gPU_Core;
			GPU_VRAM = gPU_VRAM;
			if (_wmiAcpiLib2.WmiMajorVersion >= 2)
			{
				if (num2 == 255 || num2 == 0)
				{
					GpuTemperature_int = 0;
					GpuTemperature = "N/A";
				}
				else
				{
					GpuTemperature_int = num2;
					GpuTemperature = ConvertToCurrentTemperatureUnit(GpuTemperature_int, IsUsingCelsiusDegree);
				}
			}
			else
			{
				GpuTemperature = GetGpuTemperature(IsUsingCelsiusDegree);
			}
		}
		MemoryUsage = GetMemoryUsage();
		DiskLoading = GetDiskIoLoading();
		BatteryLifePercent = GetBatteryLifePercent();
		PowerPlanName = GetPowerPlanName();
		try
		{
			string[] array = GetFanSpeed().Split(';');
			CpuFanSpeed = array[0];
			GpuFanSpeed = array[1];
			Fan_FanSpeed3 = array[2];
			Fan_FanSpeed4 = array[3];
		}
		catch
		{
		}
		if (_wmiAcpiLib2.WmiMajorVersion >= 2)
		{
			if (num == 255 || num == 0)
			{
				CpuTemperature_int = 0;
				CpuTemperature = "N/A";
			}
			else
			{
				CpuTemperature_int = num;
				CpuTemperature = ConvertToCurrentTemperatureUnit(CpuTemperature_int, IsUsingCelsiusDegree);
			}
		}
		else
		{
			CpuTemperature = GetCpuTemperature(IsUsingCelsiusDegree);
		}
		EthernetTraffic = GetEthernetTraffic();
		WifiTraffic = GetWireless80211Traffic();
		m_computer = new Computer
		{
			GPUEnabled = true
		};
		m_computer.Open();
	}

	public void UpdateExAll()
	{
		int kB_Led = 0;
		if (_wmiAcpiLib2.WmiMajorVersion >= 2)
		{
			WmiAcpiLib2.InvokeResults invokeResults = _wmiAcpiLib2.InvokeWmiMethod(WmiAcpiLib2.Methods.Get_AP, 0, new byte[6]);
			if (invokeResults.InvokeMethodResult && invokeResults.Flag > 0)
			{
				kB_Led = invokeResults.Data[3] & 3;
			}
		}
		else
		{
			bool flag = false;
			uint num = WinAndFnChange.MSI_App_Service_ReadMemoryEC(4227860723uL);
			kB_Led = (int)(num & 3);
		}
		_exmonitoringData.KB_Led = kB_Led;
	}

	public string GetAllPerfMon(bool Temperature_C = true)
	{
		UpdateAll();
		return "";
	}

	public string Get_Ex_AllPerfMon()
	{
		UpdateExAll();
		return "";
	}

	public string GetExAllPerfMon()
	{
		int num = 0;
		int num2 = 0;
		int num3 = 0;
		if (_wmiAcpiLib2.WmiMajorVersion >= 2)
		{
			WmiAcpiLib2.InvokeResults invokeResults = _wmiAcpiLib2.InvokeWmiMethod(WmiAcpiLib2.Methods.Get_Temperature, 0, new byte[3]);
			if (invokeResults.InvokeMethodResult && invokeResults.Flag > 0)
			{
				num = invokeResults.Data[0];
				num2 = invokeResults.Data[1];
				num3 = invokeResults.Data[2];
			}
		}
		if (isInit)
		{
			AMDGetGPUInfos(ref infos);
			GpuUsage = 0;
			if (infos.AMDActiveGPUClock == 0 && infos.AMDActiveGPUTemperature == 0 && infos.AMDActiveGPUVoltage == 0 && infos.AMDActiveGPUUsage == 0)
			{
				_exMonitorigData.GpuTemperature = "N/A";
			}
			else
			{
				GpuTemperature = ConvertToCurrentTemperatureUnit(infos.AMDActiveGPUTemperature, IsUsingCelsiusDegree);
			}
		}
		else if (_wmiAcpiLib2.WmiMajorVersion >= 2)
		{
			if (num2 == 255 || num2 == 0)
			{
				GpuTemperature_int = 0;
				GpuTemperature = "N/A";
			}
			else
			{
				GpuTemperature_int = num2;
				GpuTemperature = ConvertToCurrentTemperatureUnit(GpuTemperature_int, IsUsingCelsiusDegree);
			}
		}
		else
		{
			GpuTemperature = GetGpuTemperature(IsUsingCelsiusDegree);
		}
		try
		{
			string[] array = GetFanSpeed().Split(';');
			CpuFanSpeed = array[0];
			GpuFanSpeed = array[1];
			Fan_FanSpeed3 = array[2];
			Fan_FanSpeed4 = array[3];
		}
		catch
		{
		}
		_exMonitorigData.CpuTemperature = _monitoringData.CpuTemperature;
		_exMonitorigData.GpuTemperature = _monitoringData.GpuTemperature;
		_exMonitorigData.CpuFanSpeed = _monitoringData.CpuFanSpeed;
		_exMonitorigData.GpuFanSpeed = _monitoringData.GpuFanSpeed;
		_exMonitorigData.GpuFanSpeed3 = _monitoringData.GpuFanSpeed3;
		_exMonitorigData.GpuFanSpeed4 = _monitoringData.GpuFanSpeed4;
		return "";
	}

	public void Set_DCAdapter(bool controlOnOff)
	{
		if (_wmiAcpiLib2.WmiMajorVersion >= 2)
		{
			WMI20SetDCAdapter(controlOnOff);
		}
		else
		{
			SetDCAdapter(controlOnOff);
		}
	}

	private void WMI20SetDCAdapter(bool bSwitch)
	{
		WmiAcpiLib2.InvokeResults invokeResults = _wmiAcpiLib2.InvokeWmiMethod(WmiAcpiLib2.Methods.Get_Data, 191, new byte[1]);
		if (invokeResults.InvokeMethodResult && invokeResults.Flag == 1)
		{
			invokeResults.Data[0] = invokeResults.Data[0].SetBit(0, bSwitch);
			_wmiAcpiLib2.InvokeWmiMethod(WmiAcpiLib2.Methods.Set_Data, 191, new byte[1] { invokeResults.Data[0] });
		}
	}

	public bool SetDCAdapter(bool bSwitch)
	{
		bool result = false;
		int num = (bSwitch ? 1 : 0);
		try
		{
			ManagementObjectSearcher managementObjectSearcher = new ManagementObjectSearcher("root\\WMI", "SELECT * FROM MSI_AP");
			using ManagementObjectCollection.ManagementObjectEnumerator managementObjectEnumerator = managementObjectSearcher.Get().GetEnumerator();
			if (managementObjectEnumerator.MoveNext())
			{
				ManagementObject managementObject = (ManagementObject)managementObjectEnumerator.Current;
				managementObject.SetPropertyValue("AP", num);
				managementObject.Put();
				result = true;
			}
		}
		catch (ManagementException)
		{
		}
		return result;
	}

	public string GetPerfMon()
	{
		return "";
	}

	public static int LimitToRange(int value, int inclusiveMinimum, int inclusiveMaximum)
	{
		if (value < inclusiveMinimum)
		{
			return inclusiveMinimum;
		}
		if (value > inclusiveMaximum)
		{
			return inclusiveMaximum;
		}
		return value;
	}

	public static double LimitToRange(double value, double inclusiveMinimum, double inclusiveMaximum)
	{
		if (value < inclusiveMinimum)
		{
			return inclusiveMinimum;
		}
		if (value > inclusiveMaximum)
		{
			return inclusiveMaximum;
		}
		return value;
	}

	public int GetCpuUsage()
	{
		try
		{
			return (int)Math.Ceiling(LimitToRange(cpuPerformanceCounter.NextValue(), 0.0, 100.0));
		}
		catch (Exception ex)
		{
			Console.WriteLine("GetCpuUsage: " + ex.Message);
		}
		return 0;
	}

	public int GetCpuUsageViaWmiPerfOS()
	{
		try
		{
			foreach (ManagementObject item in searcher_cpu_PerfOS.Get())
			{
				object obj = item["PercentIdleTime"];
				string text = item["Name"] as string;
				try
				{
					if (text.Equals("_Total"))
					{
						try
						{
							uint num = Convert.ToUInt32(obj);
							return (int)Math.Ceiling(LimitToRange(100 - num, 0.0, 100.0));
						}
						catch (Exception ex)
						{
							Console.WriteLine("GetCpuUsageViaWmiPerfOS: " + ex.Message);
						}
					}
				}
				catch (Exception ex2)
				{
					Console.WriteLine("GetCpuUsageViaWmiPerfOS: " + ex2.Message);
				}
			}
		}
		catch (Exception ex3)
		{
			Console.WriteLine("GetCpuUsageViaWmiPerfOS: " + ex3.Message);
		}
		return 0;
	}

	public int GetGpuUsage(ref string GPU_Core, ref string GPU_Memory)
	{
		try
		{
			IHardware[] hardware = m_computer.Hardware;
			foreach (IHardware hardware2 in hardware)
			{
				if (hardware2.HardwareType != HardwareType.GpuNvidia && hardware2.HardwareType != HardwareType.GpuAti)
				{
					continue;
				}
				hardware2.Update();
				IHardware[] subHardware = hardware2.SubHardware;
				foreach (IHardware hardware3 in subHardware)
				{
					hardware3.Update();
				}
				ISensor[] sensors = hardware2.Sensors;
				for (int k = 0; k < sensors.Length; k++)
				{
					Sensor sensor = (Sensor)sensors[k];
					if (sensor.SensorType == SensorType.Clock)
					{
						if (sensor.Name.Equals("GPU Core"))
						{
							if (sensor.Value.HasValue)
							{
								GPU_Core = ((int)sensor.Value.Value).ToString();
							}
							else
							{
								GPU_Core = "N/A";
							}
						}
						if (sensor.Name.Equals("GPU Memory"))
						{
							if (sensor.Value.HasValue)
							{
								GPU_Memory = ((int)sensor.Value.Value).ToString();
							}
							else
							{
								GPU_Memory = "N/A";
							}
						}
					}
					if (sensor.SensorType == SensorType.Load && sensor.Name.Equals("GPU Core"))
					{
						if (sensor.Value.HasValue)
						{
							tmpValue = LimitToRange(sensor.Value.Value, 0.0, 100.0);
						}
						else
						{
							tmpValue = -600.0;
						}
						return (int)Math.Ceiling(tmpValue);
					}
				}
			}
		}
		catch (Exception ex)
		{
			Console.WriteLine("GetGpuUsage: " + ex.Message);
		}
		return 0;
	}

	public int GetMemoryUsage()
	{
		try
		{
			tmpValue = MemoryPerformanceCounter.NextValue();
			if (tmpValue < 0.0)
			{
				tmpValue = 0.0;
			}
			return (int)Math.Ceiling(100.0 - tmpValue * 100.0 / (double)m_iTotalMemoryInMB);
		}
		catch (Exception ex)
		{
			Console.WriteLine("GetMemoryUsage: " + ex.Message);
		}
		return 0;
	}

	public int GetDiskIoLoading()
	{
		try
		{
			return (int)Math.Ceiling(LimitToRange(LogicalDiskPerformanceCounter.NextValue(), 0.0, 100.0));
		}
		catch (Exception ex)
		{
			Console.WriteLine("GetDiskIoLoading: " + ex.Message);
		}
		return 0;
	}

	public int GetBatteryLifePercent()
	{
		try
		{
			return (int)(SystemInformation.PowerStatus.BatteryLifePercent * 100f);
		}
		catch (Exception ex)
		{
			Console.WriteLine("GetBatteryLifePercent: " + ex.Message);
		}
		return 0;
	}

	public string GetPowerPlanName()
	{
		try
		{
			foreach (ManagementObject item in Searcher_Win32_PowerPlan.Get())
			{
				if (Convert.ToBoolean(item["IsActive"].ToString()))
				{
					return item["ElementName"].ToString();
				}
			}
		}
		catch (Exception ex)
		{
			Console.WriteLine("GetPowerPlanName: " + ex.Message);
		}
		return "N/A";
	}

	public string GetSystemPowerConsumption()
	{
		nValue = 0;
		nItem = 0;
		try
		{
			nItem = 0;
			int num = 0;
			using (ManagementObjectCollection.ManagementObjectEnumerator managementObjectEnumerator = Searcher_MSI_Power.Get().GetEnumerator())
			{
				if (managementObjectEnumerator.MoveNext())
				{
					ManagementObject managementObject = (ManagementObject)managementObjectEnumerator.Current;
					num = Convert.ToInt32(managementObject["Power"].ToString()) & 1;
				}
			}
			if (num == 0)
			{
				int num2 = 0;
				int num3 = 0;
				foreach (ManagementObject item in Searcher_MSI_Battery.Get())
				{
					if (nItem == 8)
					{
						num3 = ~Convert.ToInt32(item["Master_Battery"].ToString()) / 1000;
					}
					if (nItem == 10)
					{
						num2 = Convert.ToInt32(item["Master_Battery"].ToString()) / 1000;
						break;
					}
					nItem++;
				}
				return Math.Abs(num3 * num2) + " W";
			}
			nItem = 0;
			string text = "";
			string text2 = "";
			int num4 = 0;
			int num5 = 0;
			foreach (ManagementObject item2 in Searcher_MSI_AP.Get())
			{
				nValue = Convert.ToInt16(item2["AP"].ToString());
				if (nItem == 6)
				{
					num5 = Convert.ToInt32(item2["AP"].ToString());
				}
				if (nItem == 7)
				{
					num4 = Convert.ToInt32(item2["AP"].ToString());
					break;
				}
				nItem++;
			}
			if (((num4 << 8) & 0x80) == 0)
			{
				int num6 = (num4 << 8) + num5;
				if (!isVortex)
				{
					value = (double)num6 / 331.0 * 10.0 * 19.5;
					if (value < 250.0)
					{
						return (int)value + " W";
					}
					return "AC";
				}
				value = 12.0 * ((double)num6 * 0.00322265625 / 0.057666666);
				if (value < 450.0)
				{
					return (int)value + " W";
				}
				return "AC";
			}
		}
		catch (Exception ex)
		{
			Console.WriteLine("GetSystemPowerConsumption: " + ex.Message);
		}
		return "N/A";
	}

	private string CalculateFanSpeed(int nFanSpeedHbit, int nFanSpeedLbit)
	{
		int num = 0;
		if (nFanSpeedHbit != 0 || nFanSpeedLbit != 0)
		{
			num = (int)(60000000.0 / ((double)(((nFanSpeedHbit << 8) + nFanSpeedLbit) * 2) * 62.5));
		}
		if (num < 0)
		{
			return "N/A";
		}
		return num + " RPM";
	}

	public string GetFanSpeed()
	{
		nValue = 0;
		nItem = 0;
		string text = "N/A";
		string text2 = "N/A";
		string text3 = "N/A";
		string text4 = "N/A";
		try
		{
			if (_wmiAcpiLib2.WmiMajorVersion >= 2)
			{
				WmiAcpiLib2.InvokeResults invokeResults = _wmiAcpiLib2.InvokeWmiMethod(WmiAcpiLib2.Methods.Get_Fan, 0, new byte[8]);
				if (invokeResults.InvokeMethodResult && invokeResults.Flag > 0)
				{
					text = CalculateFanSpeed(invokeResults.Data[0], invokeResults.Data[1]);
					text2 = CalculateFanSpeed(invokeResults.Data[2], invokeResults.Data[3]);
					if (_supportDatailData.FanCount > 2)
					{
						text3 = CalculateFanSpeed(invokeResults.Data[4], invokeResults.Data[5]);
						if (_supportDatailData.FanCount == 4)
						{
							text4 = CalculateFanSpeed(invokeResults.Data[6], invokeResults.Data[7]);
						}
					}
				}
			}
			else
			{
				nItem = 0;
				int num = 0;
				int num2 = 0;
				int num3 = 0;
				int num4 = 0;
				foreach (ManagementObject item in Searcher_MSI_AP.Get())
				{
					nValue = Convert.ToInt16(item["AP"].ToString());
					if (nItem == 2)
					{
						num = nValue;
					}
					if (nItem == 3)
					{
						num2 = nValue;
						if (num2 != 0 || num != 0)
						{
							num3 = (int)(60000000.0 / ((double)(((num2 << 8) + num) * 2) * 62.5));
						}
						text = ((num3 >= 0) ? (num3 + " RPM") : "N/A");
					}
					if (nItem == 4)
					{
						num = nValue;
					}
					if (nItem == 5)
					{
						num2 = nValue;
						if (num2 != 0 || num != 0)
						{
							num4 = (int)(60000000.0 / ((double)(((num2 << 8) + num) * 2) * 62.5));
						}
						text2 = ((num4 >= 0) ? (num4 + " RPM") : "N/A");
						break;
					}
					nItem++;
				}
				text3 = ((num4 >= 0) ? (num4 + " RPM") : "N/A");
				if (_supportDatailData.FanCount > 2)
				{
					uint num5 = WinAndFnChange.MSI_App_Service_ReadMemoryEC(4227860726uL);
					uint num6 = num5 >> 24;
					uint num7 = num5 << 8 >> 24;
					num4 = 0;
					if (num7 != 0 || num6 != 0)
					{
						num4 = (int)(60000000.0 / ((double)(((num7 << 8) + num6) * 2) * 62.5));
					}
					text3 = ((num4 >= 0) ? (num4 + " RPM") : "N/A");
					if (_supportDatailData.FanCount == 4)
					{
						num5 = WinAndFnChange.MSI_App_Service_ReadMemoryEC(4227860694uL);
						num6 = num5 >> 24;
						num7 = num5 << 8 >> 24;
						num4 = 0;
						if (num7 != 0 || num6 != 0)
						{
							num4 = (int)(60000000.0 / ((double)(((num7 << 8) + num6) * 2) * 62.5));
						}
						text4 = ((num4 >= 0) ? (num4 + " RPM") : "N/A");
					}
				}
			}
			return text + ";" + text2 + ";" + text3 + ";" + text4;
		}
		catch (Exception ex)
		{
			Console.WriteLine("GetFanSpeed: " + ex.Message);
		}
		return "";
	}

	private string ConvertToCurrentTemperatureUnit(int temperatureInCelsius, bool inCelsiusDegree)
	{
		return temperatureInCelsius + " ℃";
	}

	public string GetGpuTemperature(bool inCelsiusDegree)
	{
		nItem = 0;
		try
		{
			nItem = 0;
			foreach (ManagementObject item in Searcher_MSI_VGA.Get())
			{
				if (nItem == 1)
				{
					int num = Convert.ToInt16(item["VGA"].ToString());
					switch (num)
					{
					case 0:
						GpuTemperature_int = 0;
						return "N/A";
					case 255:
						GpuTemperature_int = 0;
						return "N/A";
					default:
						GpuTemperature_int = num;
						return ConvertToCurrentTemperatureUnit(num, inCelsiusDegree);
					}
				}
				nItem++;
			}
		}
		catch (Exception ex)
		{
			Console.WriteLine("GetGpuTemperature: " + ex.Message);
		}
		GpuTemperature_int = 0;
		return "N/A";
	}

	public string GetCpuTemperature(bool inCelsiusDegree)
	{
		nItem = 0;
		try
		{
			nItem = 0;
			foreach (ManagementObject item in Searcher_MSI_CPU.Get())
			{
				if (nItem == 1)
				{
					int num = Convert.ToInt16(item["CPU"].ToString());
					if (num == 255 || num == 0)
					{
						CpuTemperature_int = 0;
						return "N/A";
					}
					CpuTemperature_int = num;
					return ConvertToCurrentTemperatureUnit(num, inCelsiusDegree);
				}
				nItem++;
			}
		}
		catch (Exception ex)
		{
			Console.WriteLine("GetCpuTemperature: " + ex.Message);
		}
		CpuTemperature_int = 0;
		return "N/A";
	}

	private bool isNvidia_Card()
	{
		string text = "";
		bool result = false;
		ManagementObjectSearcher managementObjectSearcher = new ManagementObjectSearcher("root\\CIMV2", "SELECT * FROM Win32_PnPSignedDriver");
		foreach (ManagementBaseObject item in managementObjectSearcher.Get())
		{
			string text2 = (string)item.GetPropertyValue("DeviceClass");
			if (text2 == "DISPLAY" || text2 == "MONITOR")
			{
				string text3 = item.GetPropertyValue("DeviceName").ToString().ToLower();
				string text4 = item.GetPropertyValue("HardWareID").ToString();
				if (text3.Length > 0 && text3.Contains("nvidia"))
				{
					result = true;
					break;
				}
			}
		}
		managementObjectSearcher.Dispose();
		return result;
	}

	private void GetAllNIC()
	{
		try
		{
			string text = "";
			ListNetTotalPerformanceCounter_WIFI.Clear();
			ListNicWireless.Clear();
			ListNetTotalPerformanceCounter_LAN.Clear();
			ListNicEthernet.Clear();
			List<string> list = new List<string>(m_PerformanceCounterCategory.GetInstanceNames());
			NetworkInterface[] nICs = NICs;
			foreach (NetworkInterface networkInterface in nICs)
			{
				text = ConvertToPerformanceCounterInstanceName(networkInterface.Description);
				if (list.Contains(text))
				{
					if (networkInterface.NetworkInterfaceType == NetworkInterfaceType.Wireless80211)
					{
						ListNetTotalPerformanceCounter_WIFI.Add(new PerformanceCounter("Network Interface", "Bytes Total/sec", text));
						ListNicWireless.Add(networkInterface);
					}
					else if (networkInterface.NetworkInterfaceType == NetworkInterfaceType.Ethernet)
					{
						ListNetTotalPerformanceCounter_LAN.Add(new PerformanceCounter("Network Interface", "Bytes Total/sec", text));
						ListNicEthernet.Add(networkInterface);
					}
				}
			}
		}
		catch (Exception)
		{
		}
	}

	private void NetworkChange_NetworkAddressChanged(object sender, EventArgs e)
	{
		NICs = NetworkInterface.GetAllNetworkInterfaces();
		GetAllNIC();
	}

	private void NetworkChange_NetworkAvailabilityChanged(object sender, NetworkAvailabilityEventArgs e)
	{
		NICs = NetworkInterface.GetAllNetworkInterfaces();
		GetAllNIC();
	}

	private string ConvertToProperUnit(int networkTraffic)
	{
		if (networkTraffic > 1048576)
		{
			return (networkTraffic / 1048576).ToString("0.00") + " MB/s";
		}
		if (networkTraffic > 1024)
		{
			return (networkTraffic / 1024).ToString("0.00") + " KB/s";
		}
		return networkTraffic + " Bytes/s";
	}

	public int GetWireless80211Traffic()
	{
		int num = 0;
		try
		{
			for (int i = 0; i < ListNicWireless.Count; i++)
			{
				if (ListNicWireless[i].OperationalStatus == OperationalStatus.Up)
				{
					num += (int)ListNetTotalPerformanceCounter_WIFI[i].NextValue();
				}
			}
		}
		catch (Exception)
		{
		}
		return num;
	}

	public int GetEthernetTraffic()
	{
		int num = 0;
		try
		{
			for (int i = 0; i < ListNicEthernet.Count; i++)
			{
				if (ListNicEthernet[i].OperationalStatus == OperationalStatus.Up)
				{
					num += (int)ListNetTotalPerformanceCounter_LAN[i].NextValue();
				}
			}
		}
		catch (Exception)
		{
		}
		return num;
	}

	private string ConvertToPerformanceCounterInstanceName(string input)
	{
		input = input.Replace('(', '[');
		input = input.Replace(')', ']');
		input = input.Replace('#', '_');
		input = input.Replace('\\', '_');
		input = input.Replace('/', '_');
		return input;
	}
}
