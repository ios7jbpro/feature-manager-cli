using System.Runtime.InteropServices;

namespace API_Dynamic;

[Guid("89D81F5F-C147-49ED-A11C-77B20C31E7C9")]
[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
public interface IMediaRadioManagerNotifySink
{
	int OnInstanceAdd([In][MarshalAs(UnmanagedType.Interface)] IRadioInstance pRadioInstance);

	int OnInstanceRemove([In][MarshalAs(UnmanagedType.BStr)] string bstrRadioInstanceId);

	int OnInstanceRadioChange([In][MarshalAs(UnmanagedType.BStr)] string bstrRadioInstanceId, [In] DEVICE_RADIO_STATE radioState);
}
