using System.Runtime.Serialization;

namespace API_Dynamic;

[DataContract(Name = "DefineEx_MonitoringData")]
public class DefineEx_MonitoringData
{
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

	public DefineEx_MonitoringData()
	{
		Clear();
	}

	public void Clear()
	{
		CpuFanSpeed = "";
		GpuFanSpeed = "";
		GpuFanSpeed3 = "";
		GpuFanSpeed4 = "";
		CpuTemperature = "";
		GpuTemperature = "";
	}
}
