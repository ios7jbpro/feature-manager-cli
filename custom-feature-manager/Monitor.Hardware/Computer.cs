using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Security.Permissions;
using Monitor.Hardware.ATI;
using Monitor.Hardware.Nvidia;

namespace Monitor.Hardware;

public class Computer : IComputer, IElement
{
	private class Settings : ISettings
	{
		public bool Contains(string name)
		{
			return false;
		}

		public void SetValue(string name, string value)
		{
		}

		public string GetValue(string name, string value)
		{
			return value;
		}

		public void Remove(string name)
		{
		}
	}

	private readonly List<IGroup> groups = new List<IGroup>();

	private readonly ISettings settings;

	private bool open;

	private bool gpuEnabled;

	public bool GPUEnabled
	{
		get
		{
			return gpuEnabled;
		}
		[SecurityPermission(SecurityAction.LinkDemand, UnmanagedCode = true)]
		set
		{
			if (open && value != gpuEnabled)
			{
				if (value)
				{
					Add(new ATIGroup(settings));
					Add(new NvidiaGroup(settings));
				}
				else
				{
					RemoveType<ATIGroup>();
					RemoveType<NvidiaGroup>();
				}
			}
			gpuEnabled = value;
		}
	}

	public IHardware[] Hardware
	{
		get
		{
			List<IHardware> list = new List<IHardware>();
			foreach (IGroup group in groups)
			{
				IHardware[] hardware = group.Hardware;
				foreach (IHardware item in hardware)
				{
					list.Add(item);
				}
			}
			return list.ToArray();
		}
	}

	public event HardwareEventHandler HardwareAdded;

	public event HardwareEventHandler HardwareRemoved;

	public Computer()
	{
		settings = new Settings();
	}

	public Computer(ISettings settings)
	{
		this.settings = settings ?? new Settings();
	}

	private void Add(IGroup group)
	{
		if (groups.Contains(group))
		{
			return;
		}
		groups.Add(group);
		if (HardwareAdded != null)
		{
			IHardware[] hardware = group.Hardware;
			foreach (IHardware hardware2 in hardware)
			{
				HardwareAdded(hardware2);
			}
		}
	}

	private void Remove(IGroup group)
	{
		if (!groups.Contains(group))
		{
			return;
		}
		groups.Remove(group);
		if (HardwareRemoved != null)
		{
			IHardware[] hardware = group.Hardware;
			foreach (IHardware hardware2 in hardware)
			{
				HardwareRemoved(hardware2);
			}
		}
		group.Close();
	}

	private void RemoveType<T>() where T : IGroup
	{
		List<IGroup> list = new List<IGroup>();
		foreach (IGroup group in groups)
		{
			if (group is T)
			{
				list.Add(group);
			}
		}
		foreach (IGroup item in list)
		{
			Remove(item);
		}
	}

	[SecurityPermission(SecurityAction.LinkDemand, UnmanagedCode = true)]
	public void Open()
	{
		if (!open)
		{
			AddGroups();
			open = true;
		}
	}

	private void AddGroups()
	{
		if (gpuEnabled)
		{
			Add(new ATIGroup(settings));
			Add(new NvidiaGroup(settings));
		}
	}

	public void Reset()
	{
		if (open)
		{
			RemoveGroups();
			AddGroups();
		}
	}

	private static void NewSection(TextWriter writer)
	{
		for (int i = 0; i < 8; i++)
		{
			writer.Write("----------");
		}
		writer.WriteLine();
		writer.WriteLine();
	}

	private static int CompareSensor(ISensor a, ISensor b)
	{
		int num = a.SensorType.CompareTo(b.SensorType);
		if (num == 0)
		{
			return a.Index.CompareTo(b.Index);
		}
		return num;
	}

	private static void ReportHardwareSensorTree(IHardware hardware, TextWriter w, string space)
	{
		w.WriteLine("{0}|", space);
		w.WriteLine("{0}+- {1} ({2})", space, hardware.Name, hardware.Identifier);
		ISensor[] sensors = hardware.Sensors;
		Array.Sort(sensors, CompareSensor);
		ISensor[] array = sensors;
		foreach (ISensor sensor in array)
		{
			w.WriteLine("{0}|  +- {1,-14} : {2,8:G6} {3,8:G6} {4,8:G6} ({5})", space, sensor.Name, sensor.Value, sensor.Min, sensor.Max, sensor.Identifier);
		}
		IHardware[] subHardware = hardware.SubHardware;
		foreach (IHardware hardware2 in subHardware)
		{
			ReportHardwareSensorTree(hardware2, w, "|  ");
		}
	}

	private static void ReportHardwareParameterTree(IHardware hardware, TextWriter w, string space)
	{
		w.WriteLine("{0}|", space);
		w.WriteLine("{0}+- {1} ({2})", space, hardware.Name, hardware.Identifier);
		ISensor[] sensors = hardware.Sensors;
		Array.Sort(sensors, CompareSensor);
		ISensor[] array = sensors;
		foreach (ISensor sensor in array)
		{
			string text = space + "|  ";
			if (sensor.Parameters.Length <= 0)
			{
				continue;
			}
			w.WriteLine("{0}|", text);
			w.WriteLine("{0}+- {1} ({2})", text, sensor.Name, sensor.Identifier);
			foreach (IParameter parameter in sensor.Parameters)
			{
				string arg = text + "|  ";
				w.WriteLine("{0}+- {1} : {2}", arg, parameter.Name, string.Format(CultureInfo.InvariantCulture, "{0} : {1}", parameter.DefaultValue, parameter.Value));
			}
		}
		IHardware[] subHardware = hardware.SubHardware;
		foreach (IHardware hardware2 in subHardware)
		{
			ReportHardwareParameterTree(hardware2, w, "|  ");
		}
	}

	private static void ReportHardware(IHardware hardware, TextWriter w)
	{
		string report = hardware.GetReport();
		if (!string.IsNullOrEmpty(report))
		{
			NewSection(w);
			w.Write(report);
		}
		IHardware[] subHardware = hardware.SubHardware;
		foreach (IHardware hardware2 in subHardware)
		{
			ReportHardware(hardware2, w);
		}
	}

	public string GetReport()
	{
		using StringWriter stringWriter = new StringWriter(CultureInfo.InvariantCulture);
		stringWriter.WriteLine();
		stringWriter.WriteLine("Hardware Monitor Report");
		stringWriter.WriteLine();
		Version version = typeof(Computer).Assembly.GetName().Version;
		NewSection(stringWriter);
		stringWriter.Write("Version: ");
		stringWriter.WriteLine(version.ToString());
		stringWriter.WriteLine();
		NewSection(stringWriter);
		stringWriter.Write("Common Language Runtime: ");
		stringWriter.WriteLine(Environment.Version.ToString());
		stringWriter.Write("Operating System: ");
		stringWriter.WriteLine(Environment.OSVersion.ToString());
		stringWriter.Write("Process Type: ");
		stringWriter.WriteLine((IntPtr.Size == 4) ? "32-Bit" : "64-Bit");
		stringWriter.WriteLine();
		NewSection(stringWriter);
		stringWriter.WriteLine("Sensors");
		stringWriter.WriteLine();
		foreach (IGroup group in groups)
		{
			IHardware[] hardware = group.Hardware;
			foreach (IHardware hardware2 in hardware)
			{
				ReportHardwareSensorTree(hardware2, stringWriter, "");
			}
		}
		stringWriter.WriteLine();
		NewSection(stringWriter);
		stringWriter.WriteLine("Parameters");
		stringWriter.WriteLine();
		foreach (IGroup group2 in groups)
		{
			IHardware[] hardware3 = group2.Hardware;
			foreach (IHardware hardware4 in hardware3)
			{
				ReportHardwareParameterTree(hardware4, stringWriter, "");
			}
		}
		stringWriter.WriteLine();
		foreach (IGroup group3 in groups)
		{
			string report = group3.GetReport();
			if (!string.IsNullOrEmpty(report))
			{
				NewSection(stringWriter);
				stringWriter.Write(report);
			}
			IHardware[] hardware5 = group3.Hardware;
			IHardware[] array = hardware5;
			foreach (IHardware hardware6 in array)
			{
				ReportHardware(hardware6, stringWriter);
			}
		}
		return stringWriter.ToString();
	}

	public void Close()
	{
		if (open)
		{
			RemoveGroups();
			open = false;
		}
	}

	private void RemoveGroups()
	{
		while (groups.Count > 0)
		{
			IGroup obj = groups[groups.Count - 1];
			Remove(obj);
		}
	}

	public void Accept(IVisitor visitor)
	{
		if (visitor == null)
		{
			throw new ArgumentNullException("visitor");
		}
		visitor.VisitComputer(this);
	}

	public void Traverse(IVisitor visitor)
	{
		foreach (IGroup group in groups)
		{
			IHardware[] hardware = group.Hardware;
			foreach (IHardware hardware2 in hardware)
			{
				hardware2.Accept(visitor);
			}
		}
	}
}
