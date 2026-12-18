using System.Runtime.Serialization;

namespace API_Dynamic;

[DataContract(Name = "SupportDetailData")]
public class SupportDetailData
{
	[DataMember(Name = "IsSupportGPU")]
	public int IsSupportGPU { get; set; }

	[DataMember(Name = "IsSupportCPU")]
	public int IsSupportCPU { get; set; }

	[DataMember(Name = "FanCount")]
	public int FanCount { get; set; }
}
