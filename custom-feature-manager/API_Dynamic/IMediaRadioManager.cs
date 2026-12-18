using System.Runtime.InteropServices;

namespace API_Dynamic;

[Guid("6CFDCAB5-FC47-42A5-9241-074B58830E73")]
[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
public interface IMediaRadioManager
{
	int GetRadioInstances([MarshalAs(UnmanagedType.Interface)] out IRadioInstanceCollection ppCollection);

	int OnSystemRadioStateChange(SYSTEM_RADIO_STATE sysRadioState, uint uTimeoutSec);
}
