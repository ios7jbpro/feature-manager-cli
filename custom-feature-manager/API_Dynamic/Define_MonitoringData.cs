using System.Collections.Generic;
using System.Runtime.Serialization;

namespace API_Dynamic;

[DataContract(Name = "Define_MonitoringData")]
public class Define_MonitoringData
{
	[DataMember(Name = "CpuUsage")]
	public int CpuUsage { get; set; }

	[DataMember(Name = "GpuUsage")]
	public int GpuUsage { get; set; }

	[DataMember(Name = "DiskLoading")]
	public int DiskLoading { get; set; }

	[DataMember(Name = "MemoryUsage")]
	public int MemoryUsage { get; set; }

	[DataMember(Name = "BatteryLifePercent")]
	public int BatteryLifePercent { get; set; }

	[DataMember(Name = "CpuTemperature_int")]
	public int CpuTemperature_int { get; set; }

	[DataMember(Name = "GpuTemperature_int")]
	public int GpuTemperature_int { get; set; }

	[DataMember(Name = "EthernetTraffic")]
	public int EthernetTraffic { get; set; }

	[DataMember(Name = "WifiTraffic")]
	public int WifiTraffic { get; set; }

	[DataMember(Name = "PowerPlanName")]
	public string PowerPlanName { get; set; }

	[DataMember(Name = "PowerConsumption")]
	public string PowerConsumption { get; set; }

	[DataMember(Name = "CpuFanSpeed")]
	public string CpuFanSpeed { get; set; }

	[DataMember(Name = "GpuFanSpeed")]
	public string GpuFanSpeed { get; set; }

	[DataMember(Name = "GpuFanSpeed3")]
	public string GpuFanSpeed3 { get; set; }

	[DataMember(Name = "GpuFanSpeed4")]
	public string GpuFanSpeed4 { get; set; }

	[DataMember(Name = "CpuTemperature")]
	public string CpuTemperature { get; set; }

	[DataMember(Name = "GpuTemperature")]
	public string GpuTemperature { get; set; }

	[DataMember(Name = "CpuClock")]
	public string CpuClock { get; set; }

	[DataMember(Name = "CpuVClock")]
	public string CpuVClock { get; set; }

	[DataMember(Name = "GpuClock")]
	public string GpuClock { get; set; }

	[DataMember(Name = "GpuVRAM")]
	public string GpuVRAM { get; set; }

	[DataMember(Name = "CPU_Name")]
	public string CPU_Name { get; set; }

	[DataMember(Name = "GPU_Name")]
	public string GPU_Name { get; set; }

	[DataMember(Name = "TotalMemoryInMB")]
	public int TotalMemoryInMB { get; set; }

	[DataMember(Name = "UserDiskInfoList")]
	public List<Disk_Info> UserDiskInfoList { get; set; }

	public Define_MonitoringData()
	{
		Clear();
	}

	public void Clear()
	{
		CpuUsage = 0;
		GpuUsage = 0;
		DiskLoading = 0;
		MemoryUsage = 0;
		BatteryLifePercent = 0;
		CpuTemperature_int = 0;
		GpuTemperature_int = 0;
		EthernetTraffic = 0;
		WifiTraffic = 0;
		PowerPlanName = "";
		PowerConsumption = "";
		CpuFanSpeed = "";
		GpuFanSpeed = "";
		CpuTemperature = "";
		GpuTemperature = "";
		CpuClock = "";
		CpuVClock = "";
		CPU_Name = "";
		UserDiskInfoList = new List<Disk_Info>();
	}
}
