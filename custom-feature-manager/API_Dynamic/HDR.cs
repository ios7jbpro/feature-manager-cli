using Microsoft.Win32;

namespace API_Dynamic;

internal class HDR
{
	internal static bool Check_True_Color_AdobeRGB()
	{
		string text = Registry.GetValue("HKEY_LOCAL_MACHINE\\SOFTWARE\\Microsoft\\Windows NT\\CurrentVersion", "ReleaseId", "").ToString();
		string name = "SYSTEM\\CurrentControlSet\\Enum\\DISPLAY";
		RegistryKey registryKey = Registry.LocalMachine.OpenSubKey(name);
		string[] subKeyNames = registryKey.GetSubKeyNames();
		int num = subKeyNames.Length;
		bool result = false;
		for (int i = 0; i < num; i++)
		{
			try
			{
				if ((subKeyNames[i].ToLowerInvariant().Contains("auo42eb") || subKeyNames[i].ToLowerInvariant().Contains("auo41eb") || subKeyNames[i].ToLowerInvariant().Contains("auo278e")) && !string.IsNullOrWhiteSpace(text) && double.Parse(text) >= 1809.0)
				{
					return true;
				}
			}
			catch
			{
			}
		}
		return result;
	}

	internal static bool Check_MiniLED()
	{
		string text = Registry.GetValue("HKEY_LOCAL_MACHINE\\SOFTWARE\\Microsoft\\Windows NT\\CurrentVersion", "ReleaseId", "").ToString();
		string name = "SYSTEM\\CurrentControlSet\\Enum\\DISPLAY";
		RegistryKey registryKey = Registry.LocalMachine.OpenSubKey(name);
		string[] subKeyNames = registryKey.GetSubKeyNames();
		int num = subKeyNames.Length;
		bool result = false;
		for (int i = 0; i < num; i++)
		{
			try
			{
				if (subKeyNames[i].ToLowerInvariant().Contains("auo278e"))
				{
					return true;
				}
			}
			catch
			{
			}
		}
		return result;
	}
}
