using System.Runtime.InteropServices;

namespace API_Dynamic;

[Guid("E5791FAE-5665-4E0C-95BE-5FDE31644185")]
[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
public interface IRadioInstanceCollection
{
	int GetCount(out uint pcInstance);

	int GetAt(uint uIndex, [MarshalAs(UnmanagedType.Interface)] out IRadioInstance ppRadioInstance);
}
