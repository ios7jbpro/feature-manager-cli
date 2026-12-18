using System.Runtime.Serialization;

namespace API_Dynamic;

[DataContract(Name = "Define_Disk_Info")]
public class Disk_Info
{
	private bool warn = false;

	private string disk_Name;

	private double available;

	private double diskSize = 0.0;

	private bool isSSD = true;

	[DataMember(Name = "Warn")]
	public bool Warn
	{
		get
		{
			return warn;
		}
		set
		{
			warn = value;
		}
	}

	[DataMember(Name = "Disk_Name")]
	public string Disk_Name
	{
		get
		{
			return disk_Name;
		}
		set
		{
			disk_Name = value;
		}
	}

	[DataMember(Name = "Available")]
	public double Available
	{
		get
		{
			return available;
		}
		set
		{
			available = value;
		}
	}

	[DataMember(Name = "DiskSize")]
	public double DiskSize
	{
		get
		{
			return diskSize;
		}
		set
		{
			diskSize = value;
		}
	}

	[DataMember(Name = "IsSSD")]
	public bool IsSSD
	{
		get
		{
			return isSSD;
		}
		set
		{
			isSSD = value;
		}
	}
}
