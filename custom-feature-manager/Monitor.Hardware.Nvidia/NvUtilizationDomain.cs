using System.Runtime.InteropServices;

namespace Monitor.Hardware.Nvidia;

[StructLayout(LayoutKind.Sequential, Pack = 8)]
internal struct NvUtilizationDomain
{
	public bool Present;

	public int Percentage;

	public ulong Reserved;
}
