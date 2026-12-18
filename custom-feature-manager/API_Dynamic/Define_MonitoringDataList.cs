using System.Collections.Generic;
using System.Runtime.Serialization;

namespace API_Dynamic;

[DataContract(Name = "Define_MonitoringDataList")]
public class Define_MonitoringDataList
{
	[DataMember(Name = "Define_MonitoringData")]
	public List<Define_MonitoringData> List_Define_MonitoringData { get; set; }
}
