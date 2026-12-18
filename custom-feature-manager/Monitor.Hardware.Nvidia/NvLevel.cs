using System.Runtime.InteropServices;

namespace Monitor.Hardware.Nvidia;

[StructLayout(LayoutKind.Sequential, Pack = 8)]
internal struct NvLevel
{
	public int Level;

	public int Policy;
}
