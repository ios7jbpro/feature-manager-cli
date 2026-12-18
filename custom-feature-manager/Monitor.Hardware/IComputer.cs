namespace Monitor.Hardware;

public interface IComputer : IElement
{
	IHardware[] Hardware { get; }

	bool GPUEnabled { get; }

	event HardwareEventHandler HardwareAdded;

	event HardwareEventHandler HardwareRemoved;

	string GetReport();
}
