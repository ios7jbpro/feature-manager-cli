using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;
using NamedPipeClientLib;

namespace Feature_Manager;

internal sealed class CliProfile
{
	internal readonly string Name, Mode;
	internal readonly int Tag;
	private readonly string[] aliases;

	private CliProfile(string name, string mode, int tag, params string[] aliases)
	{
		Name = name;
		Mode = mode;
		Tag = tag;
		this.aliases = aliases;
	}

	internal static readonly CliProfile[] All =
	{
		new CliProfile("performance", "1", 0, "high-performance", "high performance", "extreme-performance", "extreme performance"),
		new CliProfile("balanced", "2", 1, "balanced"),
		new CliProfile("silent", "3", 2, "silent"),
		new CliProfile("super-battery", "4", 3, "super battery", "super-battery", "battery")
	};

	internal static CliProfile Parse(string value)
	{
		if (value == null)
		{
			return null;
		}
		string normalized = value.Trim().Replace('_', '-').Replace(' ', '-');
		foreach (CliProfile profile in All)
		{
			if (string.Equals(profile.Name, normalized, StringComparison.OrdinalIgnoreCase))
			{
				return profile;
			}
			foreach (string alias in profile.aliases)
			{
				if (string.Equals(alias, normalized, StringComparison.OrdinalIgnoreCase))
				{
					return profile;
				}
			}
		}
		return null;
	}

	internal static CliProfile FromMode(string mode)
	{
		foreach (CliProfile profile in All)
		{
			if (string.Equals(profile.Mode, mode, StringComparison.Ordinal))
			{
				return profile;
			}
		}
		return null;
	}
}

internal static class ProfileCli
{
	private const string Scenario = @"SOFTWARE\WOW6432Node\MSI\Feature Manager\Component\Base Module\User Scenario";
	private const string Usage =
		"Usage: msi-profile list\n" +
		"       msi-profile get\n" +
		"       msi-profile set <profile>\n" +
		"       Feature_Manager.exe --cli list|get|set <profile>\n" +
		"Profiles: performance, balanced, silent, super-battery\n" +
		"Exit codes: 0 = success, 1 = unavailable or unconfirmed, 2 = invalid arguments.";

	[DllImport("kernel32.dll", SetLastError = true)]
	private static extern bool AttachConsole(int processId);

	internal static int Run(string[] args)
	{
		try
		{
			AttachConsole(-1);
		}
		catch
		{
		}
		TextWriter output = Console.Out;
		TextWriter error = Console.Error;
		// MSI's pipe client prints connection status on stdout. Keep CLI stdout clean.
		Console.SetOut(TextWriter.Null);
		try
		{
			if (args.Length == 1 && IsHelp(args[0]))
			{
				output.WriteLine(Usage);
				return 0;
			}
			if (args.Length == 1 && EqualsIgnoreCase(args[0], "list"))
			{
				foreach (CliProfile profile in CliProfile.All)
				{
					output.WriteLine(profile.Name);
				}
				return 0;
			}
			if (args.Length == 1 && EqualsIgnoreCase(args[0], "get"))
			{
				CliProfile saved = ReadSavedProfile(true);
				if (saved == null)
				{
					throw new InvalidOperationException("Feature Manager has no recognized saved profile (Mode 1 through 4).");
				}
				output.WriteLine(saved.Name);
				return 0;
			}
			if (args.Length == 2 && EqualsIgnoreCase(args[0], "set"))
			{
				CliProfile target = CliProfile.Parse(args[1]);
				if (target == null)
				{
					return BadUsage();
				}
				return RunSet(target, output);
			}
			return BadUsage();
		}
		catch (Exception ex)
		{
			error.WriteLine("msi-profile: " + ex.Message);
			return 1;
		}
		finally
		{
			try
			{
				output.Flush();
				error.Flush();
			}
			catch
			{
			}
		}
	}

	private static int RunSet(CliProfile target, TextWriter output)
	{
		// App(true) stays in this process (no service self-delegation). MainWindow(true)
		// initializes the vendor apply path without showing a window or tray icon.
		App app = new App(true);
		MainWindow window = new MainWindow(true);
		try
		{
			bool written = window.ApplyProfileFromCli(target);
			if (!written)
			{
				throw new InvalidOperationException("MSI Foundation Service rejected the Mode update.");
			}
			CliProfile confirmed = ReadSavedProfile(false);
			if (confirmed == null || confirmed.Name != target.Name)
			{
				throw new InvalidOperationException("Feature Manager did not confirm the requested profile: " + target.Name + ".");
			}
			output.WriteLine(target.Name);
			return 0;
		}
		finally
		{
			window.DisposeCli();
		}
	}

	private static CliProfile ReadSavedProfile(bool connect)
	{
		if (connect && !ConnectService())
		{
			throw new InvalidOperationException("Cannot connect to MSI Foundation Service (MSI_SERVICE_2).");
		}
		bool success = false;
		string mode = NativeNamedPipeClient.ReadRegistry(NativeNamedPipeClient.RegistryRoot.LocalMachine, Scenario, "Mode", out success);
		if (!success)
		{
			throw new InvalidOperationException("MSI Foundation Service could not read the saved User Scenario Mode.");
		}
		return CliProfile.FromMode(mode);
	}

	private static bool ConnectService()
	{
		for (int attempt = 0; attempt < 10; attempt++)
		{
			if (NativeNamedPipeClient.ConnectNamedPipeServer(IntPtr.Zero))
			{
				return true;
			}
			Thread.Sleep(500);
		}
		return false;
	}

	private static bool IsHelp(string value)
	{
		return EqualsIgnoreCase(value, "--help") || EqualsIgnoreCase(value, "-h") || EqualsIgnoreCase(value, "/?") || EqualsIgnoreCase(value, "help");
	}

	private static bool EqualsIgnoreCase(string left, string right)
	{
		return string.Equals(left, right, StringComparison.OrdinalIgnoreCase);
	}

	private static int BadUsage()
	{
		Console.Error.WriteLine(Usage);
		return 2;
	}
}
