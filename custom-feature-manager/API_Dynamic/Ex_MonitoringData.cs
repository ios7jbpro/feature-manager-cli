using System.Runtime.Serialization;

namespace API_Dynamic;

[DataContract(Name = "Ex_MonitoringData")]
public class Ex_MonitoringData
{
	[DataMember(Name = "KB_Led")]
	public int KB_Led { get; set; }

	[DataMember(Name = "FanCount")]
	public int FanCount { get; set; }

	public Ex_MonitoringData()
	{
		Clear();
	}

	public void Clear()
	{
		KB_Led = 0;
		FanCount = 2;
	}
}
