using System;
using System.Globalization;
using System.Text;

namespace Monitor.Hardware.Nvidia;

internal class NvidiaGPU : Hardware
{
	private readonly int adapterIndex;

	private readonly NvPhysicalGpuHandle handle;

	private readonly NvDisplayHandle? displayHandle;

	private readonly Sensor[] clocks;

	private readonly Sensor[] loads;

	public override HardwareType HardwareType => HardwareType.GpuNvidia;

	public NvidiaGPU(int adapterIndex, NvPhysicalGpuHandle handle, NvDisplayHandle? displayHandle, ISettings settings)
		: base(GetName(handle), new Identifier("nvidiagpu", adapterIndex.ToString(CultureInfo.InvariantCulture)), settings)
	{
		this.adapterIndex = adapterIndex;
		this.handle = handle;
		this.displayHandle = displayHandle;
		clocks = new Sensor[2];
		clocks[0] = new Sensor("GPU Core", 0, SensorType.Clock, this, settings);
		clocks[1] = new Sensor("GPU Memory", 1, SensorType.Clock, this, settings);
		for (int i = 0; i < clocks.Length; i++)
		{
			ActivateSensor(clocks[i]);
		}
		loads = new Sensor[1];
		loads[0] = new Sensor("GPU Core", 0, SensorType.Load, this, settings);
		Update();
	}

	private static string GetName(NvPhysicalGpuHandle handle)
	{
		if (NVAPI.NvAPI_GPU_GetFullName(handle, out var text) == NvStatus.OK)
		{
			return "NVIDIA " + text.Trim();
		}
		return "NVIDIA";
	}

	private uint[] GetClocks()
	{
		NvClocks nvClocks = new NvClocks
		{
			Version = NVAPI.GPU_CLOCKS_VER,
			Clock = new uint[288]
		};
		if (NVAPI.NvAPI_GPU_GetAllClocks != null && NVAPI.NvAPI_GPU_GetAllClocks(handle, ref nvClocks) == NvStatus.OK)
		{
			return nvClocks.Clock;
		}
		return null;
	}

	public override void Update()
	{
		uint[] array = GetClocks();
		if (array != null)
		{
			clocks[1].Value = 0.001f * (float)array[8];
			if (array[30] != 0)
			{
				clocks[0].Value = 0.0005f * (float)array[30];
			}
			else
			{
				clocks[0].Value = 0.001f * (float)array[0];
			}
		}
		try
		{
			NvDynamicPstatesInfoEx dynamicPstatesInfoEx = new NvDynamicPstatesInfoEx
			{
				Version = NVAPI.GPU_DYNAMIC_PSTATES_INFO_EX_VER,
				UtilizationDomains = new NvUtilizationDomainEx[8]
			};
			if (NVAPI.NvAPI_GPU_GetDynamicPstatesInfoEx != null && NVAPI.NvAPI_GPU_GetDynamicPstatesInfoEx(handle, ref dynamicPstatesInfoEx) == NvStatus.OK)
			{
				for (int i = 0; i < loads.Length; i++)
				{
					if (dynamicPstatesInfoEx.UtilizationDomains[i].Present)
					{
						loads[i].Value = dynamicPstatesInfoEx.UtilizationDomains[i].Percentage;
						ActivateSensor(loads[i]);
					}
				}
				return;
			}
			NvDynamicPstatesInfo dynamicPstatesInfo = new NvDynamicPstatesInfo
			{
				Version = NVAPI.GPU_DYNAMIC_PSTATES_INFO_VER,
				UtilizationDomains = new NvUtilizationDomain[8]
			};
			if (NVAPI.NvAPI_GPU_GetDynamicPstatesInfo == null || NVAPI.NvAPI_GPU_GetDynamicPstatesInfo(handle, ref dynamicPstatesInfo) != NvStatus.OK)
			{
				return;
			}
			for (int j = 0; j < loads.Length; j++)
			{
				if (dynamicPstatesInfo.UtilizationDomains[j].Present)
				{
					loads[j].Value = dynamicPstatesInfo.UtilizationDomains[j].Percentage;
					ActivateSensor(loads[j]);
				}
			}
		}
		catch (Exception)
		{
		}
	}

	public override string GetReport()
	{
		StringBuilder stringBuilder = new StringBuilder();
		stringBuilder.AppendLine("Nvidia GPU");
		stringBuilder.AppendLine();
		stringBuilder.AppendFormat("Name: {0}{1}", name, Environment.NewLine);
		stringBuilder.AppendFormat("Index: {0}{1}", adapterIndex, Environment.NewLine);
		if (displayHandle.HasValue && NVAPI.NvAPI_GetDisplayDriverVersion != null)
		{
			NvDisplayDriverVersion displayDriverVersion = new NvDisplayDriverVersion
			{
				Version = NVAPI.DISPLAY_DRIVER_VERSION_VER
			};
			if (NVAPI.NvAPI_GetDisplayDriverVersion(displayHandle.Value, ref displayDriverVersion) == NvStatus.OK)
			{
				stringBuilder.Append("Driver Version: ");
				stringBuilder.Append(displayDriverVersion.DriverVersion / 100);
				stringBuilder.Append(".");
				stringBuilder.Append((displayDriverVersion.DriverVersion % 100).ToString("00", CultureInfo.InvariantCulture));
				stringBuilder.AppendLine();
				stringBuilder.Append("Driver Branch: ");
				stringBuilder.AppendLine(displayDriverVersion.BuildBranch);
			}
		}
		stringBuilder.AppendLine();
		if (NVAPI.NvAPI_GPU_GetPCIIdentifiers != null && NVAPI.NvAPI_GPU_GetPCIIdentifiers(handle, out var deviceId, out var subSystemId, out var revisionId, out var extDeviceId) == NvStatus.OK)
		{
			stringBuilder.Append("DeviceID: 0x");
			stringBuilder.AppendLine(deviceId.ToString("X", CultureInfo.InvariantCulture));
			stringBuilder.Append("SubSystemID: 0x");
			stringBuilder.AppendLine(subSystemId.ToString("X", CultureInfo.InvariantCulture));
			stringBuilder.Append("RevisionID: 0x");
			stringBuilder.AppendLine(revisionId.ToString("X", CultureInfo.InvariantCulture));
			stringBuilder.Append("ExtDeviceID: 0x");
			stringBuilder.AppendLine(extDeviceId.ToString("X", CultureInfo.InvariantCulture));
			stringBuilder.AppendLine();
		}
		if (NVAPI.NvAPI_GPU_GetThermalSettings != null)
		{
			NvGPUThermalSettings gpuThermalSettings = new NvGPUThermalSettings
			{
				Version = NVAPI.GPU_THERMAL_SETTINGS_VER,
				Count = 3u,
				Sensor = new NvSensor[3]
			};
			NvStatus nvStatus = NVAPI.NvAPI_GPU_GetThermalSettings(handle, 15, ref gpuThermalSettings);
			stringBuilder.AppendLine("Thermal Settings");
			stringBuilder.AppendLine();
			if (nvStatus == NvStatus.OK)
			{
				for (int i = 0; i < gpuThermalSettings.Count; i++)
				{
					stringBuilder.AppendFormat(" Sensor[{0}].Controller: {1}{2}", i, gpuThermalSettings.Sensor[i].Controller, Environment.NewLine);
					stringBuilder.AppendFormat(" Sensor[{0}].DefaultMinTemp: {1}{2}", i, gpuThermalSettings.Sensor[i].DefaultMinTemp, Environment.NewLine);
					stringBuilder.AppendFormat(" Sensor[{0}].DefaultMaxTemp: {1}{2}", i, gpuThermalSettings.Sensor[i].DefaultMaxTemp, Environment.NewLine);
					stringBuilder.AppendFormat(" Sensor[{0}].CurrentTemp: {1}{2}", i, gpuThermalSettings.Sensor[i].CurrentTemp, Environment.NewLine);
					stringBuilder.AppendFormat(" Sensor[{0}].Target: {1}{2}", i, gpuThermalSettings.Sensor[i].Target, Environment.NewLine);
				}
			}
			else
			{
				stringBuilder.Append(" Status: ");
				stringBuilder.AppendLine(nvStatus.ToString());
			}
			stringBuilder.AppendLine();
		}
		if (NVAPI.NvAPI_GPU_GetAllClocks != null)
		{
			NvClocks nvClocks = new NvClocks
			{
				Version = NVAPI.GPU_CLOCKS_VER,
				Clock = new uint[288]
			};
			NvStatus nvStatus2 = NVAPI.NvAPI_GPU_GetAllClocks(handle, ref nvClocks);
			stringBuilder.AppendLine("Clocks");
			stringBuilder.AppendLine();
			if (nvStatus2 == NvStatus.OK)
			{
				for (int j = 0; j < nvClocks.Clock.Length; j++)
				{
					if (nvClocks.Clock[j] != 0)
					{
						stringBuilder.AppendFormat(" Clock[{0}]: {1}{2}", j, nvClocks.Clock[j], Environment.NewLine);
					}
				}
			}
			else
			{
				stringBuilder.Append(" Status: ");
				stringBuilder.AppendLine(nvStatus2.ToString());
			}
			stringBuilder.AppendLine();
		}
		if (NVAPI.NvAPI_GPU_GetTachReading != null)
		{
			NvStatus nvStatus3 = NVAPI.NvAPI_GPU_GetTachReading(handle, out var value);
			stringBuilder.AppendLine("Tachometer");
			stringBuilder.AppendLine();
			if (nvStatus3 == NvStatus.OK)
			{
				stringBuilder.AppendFormat(" Value: {0}{1}", value, Environment.NewLine);
			}
			else
			{
				stringBuilder.Append(" Status: ");
				stringBuilder.AppendLine(nvStatus3.ToString());
			}
			stringBuilder.AppendLine();
		}
		if (NVAPI.NvAPI_GPU_GetDynamicPstatesInfoEx != null)
		{
			NvDynamicPstatesInfoEx dynamicPstatesInfoEx = new NvDynamicPstatesInfoEx
			{
				Version = NVAPI.GPU_DYNAMIC_PSTATES_INFO_EX_VER,
				UtilizationDomains = new NvUtilizationDomainEx[8]
			};
			NvStatus nvStatus4 = NVAPI.NvAPI_GPU_GetDynamicPstatesInfoEx(handle, ref dynamicPstatesInfoEx);
			stringBuilder.AppendLine("Utilization Domains Ex");
			stringBuilder.AppendLine();
			if (nvStatus4 == NvStatus.OK)
			{
				for (int k = 0; k < dynamicPstatesInfoEx.UtilizationDomains.Length; k++)
				{
					if (dynamicPstatesInfoEx.UtilizationDomains[k].Present)
					{
						stringBuilder.AppendFormat(" Percentage[{0}]: {1}{2}", k, dynamicPstatesInfoEx.UtilizationDomains[k].Percentage, Environment.NewLine);
					}
				}
			}
			else
			{
				stringBuilder.Append(" Status: ");
				stringBuilder.AppendLine(nvStatus4.ToString());
			}
			stringBuilder.AppendLine();
		}
		if (NVAPI.NvAPI_GPU_GetDynamicPstatesInfo != null)
		{
			NvDynamicPstatesInfo dynamicPstatesInfo = new NvDynamicPstatesInfo
			{
				Version = NVAPI.GPU_DYNAMIC_PSTATES_INFO_VER,
				UtilizationDomains = new NvUtilizationDomain[8]
			};
			NvStatus nvStatus5 = NVAPI.NvAPI_GPU_GetDynamicPstatesInfo(handle, ref dynamicPstatesInfo);
			stringBuilder.AppendLine("Utilization Domains");
			stringBuilder.AppendLine();
			if (nvStatus5 == NvStatus.OK)
			{
				for (int l = 0; l < dynamicPstatesInfo.UtilizationDomains.Length; l++)
				{
					if (dynamicPstatesInfo.UtilizationDomains[l].Present)
					{
						stringBuilder.AppendFormat(" Percentage[{0}]: {1}{2}", l, dynamicPstatesInfo.UtilizationDomains[l].Percentage, Environment.NewLine);
					}
				}
			}
			else
			{
				stringBuilder.Append(" Status: ");
				stringBuilder.AppendLine(nvStatus5.ToString());
			}
			stringBuilder.AppendLine();
		}
		if (NVAPI.NvAPI_GPU_GetCoolerSettings != null)
		{
			NvGPUCoolerSettings gpuCoolerSettings = new NvGPUCoolerSettings
			{
				Version = NVAPI.GPU_COOLER_SETTINGS_VER,
				Cooler = new NvCooler[20]
			};
			NvStatus nvStatus6 = NVAPI.NvAPI_GPU_GetCoolerSettings(handle, 0, ref gpuCoolerSettings);
			stringBuilder.AppendLine("Cooler Settings");
			stringBuilder.AppendLine();
			if (nvStatus6 == NvStatus.OK)
			{
				for (int m = 0; m < gpuCoolerSettings.Count; m++)
				{
					stringBuilder.AppendFormat(" Cooler[{0}].Type: {1}{2}", m, gpuCoolerSettings.Cooler[m].Type, Environment.NewLine);
					stringBuilder.AppendFormat(" Cooler[{0}].Controller: {1}{2}", m, gpuCoolerSettings.Cooler[m].Controller, Environment.NewLine);
					stringBuilder.AppendFormat(" Cooler[{0}].DefaultMin: {1}{2}", m, gpuCoolerSettings.Cooler[m].DefaultMin, Environment.NewLine);
					stringBuilder.AppendFormat(" Cooler[{0}].DefaultMax: {1}{2}", m, gpuCoolerSettings.Cooler[m].DefaultMax, Environment.NewLine);
					stringBuilder.AppendFormat(" Cooler[{0}].CurrentMin: {1}{2}", m, gpuCoolerSettings.Cooler[m].CurrentMin, Environment.NewLine);
					stringBuilder.AppendFormat(" Cooler[{0}].CurrentMax: {1}{2}", m, gpuCoolerSettings.Cooler[m].CurrentMax, Environment.NewLine);
					stringBuilder.AppendFormat(" Cooler[{0}].CurrentLevel: {1}{2}", m, gpuCoolerSettings.Cooler[m].CurrentLevel, Environment.NewLine);
					stringBuilder.AppendFormat(" Cooler[{0}].DefaultPolicy: {1}{2}", m, gpuCoolerSettings.Cooler[m].DefaultPolicy, Environment.NewLine);
					stringBuilder.AppendFormat(" Cooler[{0}].CurrentPolicy: {1}{2}", m, gpuCoolerSettings.Cooler[m].CurrentPolicy, Environment.NewLine);
					stringBuilder.AppendFormat(" Cooler[{0}].Target: {1}{2}", m, gpuCoolerSettings.Cooler[m].Target, Environment.NewLine);
					stringBuilder.AppendFormat(" Cooler[{0}].ControlType: {1}{2}", m, gpuCoolerSettings.Cooler[m].ControlType, Environment.NewLine);
					stringBuilder.AppendFormat(" Cooler[{0}].Active: {1}{2}", m, gpuCoolerSettings.Cooler[m].Active, Environment.NewLine);
				}
			}
			else
			{
				stringBuilder.Append(" Status: ");
				stringBuilder.AppendLine(nvStatus6.ToString());
			}
			stringBuilder.AppendLine();
		}
		if (NVAPI.NvAPI_GetDisplayDriverMemoryInfo != null && displayHandle.HasValue)
		{
			NvDisplayDriverMemoryInfo memoryInfo = new NvDisplayDriverMemoryInfo
			{
				Version = NVAPI.DISPLAY_DRIVER_MEMORY_INFO_VER,
				Values = new uint[5]
			};
			NvStatus nvStatus7 = NVAPI.NvAPI_GetDisplayDriverMemoryInfo(displayHandle.Value, ref memoryInfo);
			stringBuilder.AppendLine("Memory Info");
			stringBuilder.AppendLine();
			if (nvStatus7 == NvStatus.OK)
			{
				for (int n = 0; n < memoryInfo.Values.Length; n++)
				{
					stringBuilder.AppendFormat(" Value[{0}]: {1}{2}", n, memoryInfo.Values[n], Environment.NewLine);
				}
			}
			else
			{
				stringBuilder.Append(" Status: ");
				stringBuilder.AppendLine(nvStatus7.ToString());
			}
			stringBuilder.AppendLine();
		}
		if (NVAPI.NvAPI_GPU_ClientFanCoolersGetStatus != null)
		{
			NvFanCoolersStatus fanCoolersStatus = new NvFanCoolersStatus
			{
				Version = NVAPI.GPU_FAN_COOLERS_STATUS_VER,
				Items = new NvFanCoolersStatusItem[32]
			};
			NvStatus nvStatus8 = NVAPI.NvAPI_GPU_ClientFanCoolersGetStatus(handle, ref fanCoolersStatus);
			stringBuilder.AppendLine("Fan Coolers Status");
			stringBuilder.AppendLine();
			if (nvStatus8 == NvStatus.OK)
			{
				for (int num = 0; num < fanCoolersStatus.Count; num++)
				{
					stringBuilder.AppendFormat(" Items[{0}].Type: {1}{2}", num, fanCoolersStatus.Items[num].Type, Environment.NewLine);
					stringBuilder.AppendFormat(" Items[{0}].CurrentRpm: {1}{2}", num, fanCoolersStatus.Items[num].CurrentRpm, Environment.NewLine);
					stringBuilder.AppendFormat(" Items[{0}].CurrentMinLevel: {1}{2}", num, fanCoolersStatus.Items[num].CurrentMinLevel, Environment.NewLine);
					stringBuilder.AppendFormat(" Items[{0}].CurrentMaxLevel: {1}{2}", num, fanCoolersStatus.Items[num].CurrentMaxLevel, Environment.NewLine);
					stringBuilder.AppendFormat(" Items[{0}].CurrentLevel: {1}{2}", num, fanCoolersStatus.Items[num].CurrentLevel, Environment.NewLine);
				}
			}
			else
			{
				stringBuilder.Append(" Status: ");
				stringBuilder.AppendLine(nvStatus8.ToString());
			}
			stringBuilder.AppendLine();
		}
		return stringBuilder.ToString();
	}

	private void SoftwareControlValueChanged(IControl control)
	{
		NvGPUCoolerLevels gpuCoolerLevels = new NvGPUCoolerLevels
		{
			Version = NVAPI.GPU_COOLER_LEVELS_VER,
			Levels = new NvLevel[20]
		};
		gpuCoolerLevels.Levels[0].Level = (int)control.SoftwareValue;
		gpuCoolerLevels.Levels[0].Policy = 1;
		NVAPI.NvAPI_GPU_SetCoolerLevels(handle, 0, ref gpuCoolerLevels);
	}

	private void ControlModeChanged(IControl control)
	{
		switch (control.ControlMode)
		{
		case ControlMode.Undefined:
			break;
		case ControlMode.Default:
			SetDefaultFanSpeed();
			break;
		case ControlMode.Software:
			SoftwareControlValueChanged(control);
			break;
		}
	}

	private void SetDefaultFanSpeed()
	{
		NvGPUCoolerLevels gpuCoolerLevels = new NvGPUCoolerLevels
		{
			Version = NVAPI.GPU_COOLER_LEVELS_VER,
			Levels = new NvLevel[20]
		};
		gpuCoolerLevels.Levels[0].Policy = 32;
		NVAPI.NvAPI_GPU_SetCoolerLevels(handle, 0, ref gpuCoolerLevels);
	}

	public override void Close()
	{
		base.Close();
	}
}
