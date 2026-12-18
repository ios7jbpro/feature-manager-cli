using System;
using System.CodeDom.Compiler;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Security.Principal;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows;
using System.Windows.Forms;
using NamedPipeClientLib;

namespace Feature_Manager;

public class App : System.Windows.Application
{
	public static string __TEMP_FOLDER_PATH__ = "HKEY_LOCAL_MACHINE\\SOFTWARE\\Wow6432Node\\MSI\\Feature Manager\\Component\\Base Module\\User Scenario";

	public static string __TEMP_FOLDER_PATH_Service_ = "SOFTWARE\\Wow6432Node\\MSI\\Feature Manager\\Component\\Base Module\\User Scenario";

	public static bool isNewEC = false;

	public static string HookName;

	private static Mutex mutex;

	internal static bool IsAlreadyRunning
	{
		get
		{
			string location = Assembly.GetEntryAssembly().Location;
			FileSystemInfo fileSystemInfo = new FileInfo(location);
			string name = fileSystemInfo.Name.Replace(".exe", "");
			mutex = new Mutex(initiallyOwned: true, name, out var createdNew);
			if (createdNew)
			{
				mutex.ReleaseMutex();
			}
			return !createdNew;
		}
	}

	private static bool IsElevated => new WindowsPrincipal(WindowsIdentity.GetCurrent()).IsInRole(WindowsBuiltInRole.Administrator);

	private static string CleanInput(string strIn)
	{
		try
		{
			return Regex.Replace(strIn, "[^\\w\\.@-]", "", RegexOptions.None, TimeSpan.FromSeconds(1.5));
		}
		catch (RegexMatchTimeoutException)
		{
			return string.Empty;
		}
	}

	public App() : this(false)
	{
	}

	internal App(bool cliMode)
	{
		string[] commandLineArgs = Environment.GetCommandLineArgs();
		bool flag = NativeNamedPipeClient.ConnectNamedPipeServer(IntPtr.Zero);
		int num = 0;
		while (!flag)
		{
			num++;
			SpinWait.SpinUntil(() => false, 1000);
			if (num == 10)
			{
				if (cliMode)
				{
					throw new InvalidOperationException("Cannot connect to MSI Foundation Service (MSI_SERVICE_2).");
				}
				Shutdown();
				return;
			}
			flag = NativeNamedPipeClient.ConnectNamedPipeServer(IntPtr.Zero);
		}
		isNewEC = NativeNamedPipeClient.WMI2.WmiMajorVersion > 1;
		string userName = Environment.UserName;
		HookName = CleanInput(userName);
		if (string.IsNullOrWhiteSpace(HookName))
		{
			HookName = "FW_CH";
		}
		if (cliMode)
		{
			// CLI calls run in the caller's context: do not hand startup back to
			// MSI Foundation Service, and do not start the tray application.
			return;
		}
		int processID = -1;
		bool runSuccess = false;
		string fileName = System.Windows.Forms.Application.StartupPath + "\\Feature Manager Service.exe";
		string text = NativeNamedPipeClient.RunExecutableByService(new ProcessStartInfo
		{
			FileName = fileName,
			Arguments = "/disable"
		}, out processID, out runSuccess);
		if (!IsElevated)
		{
			int processID2 = -1;
			bool runSuccess2 = false;
			string text2 = NativeNamedPipeClient.RunExecutableByService(new ProcessStartInfo
			{
				FileName = commandLineArgs[0],
				Arguments = HookName
			}, out processID2, out runSuccess2);
			Shutdown();
		}
		else if (commandLineArgs.Count() == 2)
		{
			HookName = commandLineArgs[1];
			if (IsAlreadyRunning)
			{
				NativeNamedPipeClient.WriteRegistry(NativeNamedPipeClient.RegistryRoot.LocalMachine, __TEMP_FOLDER_PATH_Service_, HookName, "1");
				Shutdown();
			}
			else
			{
				NativeNamedPipeClient.WriteRegistry(NativeNamedPipeClient.RegistryRoot.LocalMachine, __TEMP_FOLDER_PATH_Service_, HookName, "0");
			}
		}
		else if (IsAlreadyRunning)
		{
			NativeNamedPipeClient.WriteRegistry(NativeNamedPipeClient.RegistryRoot.LocalMachine, __TEMP_FOLDER_PATH_Service_, HookName, "1");
			Shutdown();
		}
		else
		{
			NativeNamedPipeClient.WriteRegistry(NativeNamedPipeClient.RegistryRoot.LocalMachine, __TEMP_FOLDER_PATH_Service_, HookName, "0");
		}
	}

	[DebuggerNonUserCode]
	[GeneratedCode("PresentationBuildTasks", "4.0.0.0")]
	public void InitializeComponent()
	{
		StartupUri = new Uri("MainWindow.xaml", UriKind.Relative);
	}

	[STAThread]
	[DebuggerNonUserCode]
	[GeneratedCode("PresentationBuildTasks", "4.0.0.0")]
	public static int Main(string[] args)
	{
		string executable = Path.GetFileNameWithoutExtension(Assembly.GetEntryAssembly().Location);
		bool cli = string.Equals(executable, "msi-profile", StringComparison.OrdinalIgnoreCase);
		if (cli)
		{
			int cliExit = ProfileCli.Run(args);
			Environment.Exit(cliExit);
		}
		if (args.Length > 0 && string.Equals(args[0], "--cli", StringComparison.OrdinalIgnoreCase))
		{
			int cliExit = ProfileCli.Run(args.Skip(1).ToArray());
			Environment.Exit(cliExit);
		}
		App app = new App();
		app.InitializeComponent();
		return app.Run();
	}
}
