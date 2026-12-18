using System;
using System.Runtime.InteropServices;

namespace API_Dynamic;

[Guid("70AA1C9E-F2B4-4C61-86D3-6B9FB75FD1A2")]
[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
public interface IRadioInstance
{
	int GetRadioManagerSignature(out Guid pguidSignature);

	int GetInstanceSignature([Out][MarshalAs(UnmanagedType.BStr)] string pbstrId);

	int GetFriendlyName([In] int lcid, [Out][MarshalAs(UnmanagedType.BStr)] string pbstrName);

	int GetRadioState(out DEVICE_RADIO_STATE pRadioState);

	int SetRadioState(DEVICE_RADIO_STATE radioState, uint uTimeoutSec);

	bool IsMultiComm();

	bool IsAssociatingDevice();
}
