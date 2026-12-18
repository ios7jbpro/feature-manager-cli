using System.Collections.Generic;
using System.Runtime.Serialization;

namespace API_Dynamic;

[DataContract(Name = "Define_GPU_Data")]
public class Define_GPU_Data
{
	[DataContract(Name = "SupportGPUList")]
	public class SupportGPUList
	{
		[DataMember(Name = "Name")]
		public string Name { get; set; }

		[DataMember(Name = "GPU_Core")]
		public int GPU_Core { get; set; }

		[DataMember(Name = "GPU_Core_Max")]
		public int GPU_Core_Max { get; set; }

		[DataMember(Name = "GPU_Core_Min")]
		public int GPU_Core_Min { get; set; }

		[DataMember(Name = "GPU_VRAM")]
		public int GPU_VRAM { get; set; }

		[DataMember(Name = "GPU_VRAM_Max")]
		public int GPU_VRAM_Max { get; set; }

		[DataMember(Name = "GPU_VRAM_Min")]
		public int GPU_VRAM_Min { get; set; }
	}

	[DataMember(Name = "GPU")]
	public List<SupportGPUList> List_GPU_Data { get; set; }
}
