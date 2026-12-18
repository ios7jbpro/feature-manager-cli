using System;
using System.Runtime.InteropServices;

namespace Dragon_Center.Libraries;

public static class NativeMethods
{
	public const uint ES_CONTINUOUS = 2147483648u;

	public const uint ES_SYSTEM_REQUIRED = 1u;

	public const uint ES_AWAYMODE_REQUIRED = 64u;

	[DllImport("User32.dll", CharSet = CharSet.Auto)]
	public static extern IntPtr GetWindowLong(IntPtr hWnd, int nIndex);

	[DllImport("User32.dll", CharSet = CharSet.Auto)]
	public static extern IntPtr SetWindowLong(IntPtr hWnd, int nIndex, int dwNewLong);

	[DllImport("User32.dll")]
	public static extern IntPtr FindWindow(string lpClassName, string lpWindowName);

	[DllImport("User32.dll")]
	public static extern IntPtr FindWindowEx(IntPtr hwndParent, int hwndChildAfter, string lpszClass, string lpszWindow);

	[DllImport("user32.dll ", CharSet = CharSet.Unicode)]
	public static extern IntPtr PostMessage(IntPtr hwnd, uint wMsg, IntPtr wParam, IntPtr lParam);

	[DllImport("user32.dll")]
	public static extern IntPtr SendMessage(IntPtr hWnd, uint Msg, UIntPtr wParam, IntPtr lParam);

	[DllImport("User32.dll", CharSet = CharSet.Auto)]
	public static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);

	[DllImport("user32.dll", CharSet = CharSet.Auto, SetLastError = true)]
	public static extern uint RegisterWindowMessage(string lpString);

	[DllImport("kernel32.dll", CharSet = CharSet.Auto)]
	public static extern void OutputDebugString(string message);

	[DllImport("kernel32.dll")]
	public static extern uint SetThreadExecutionState(uint esFlags);

	[DllImport("user32.dll", SetLastError = true)]
	public static extern long SetParent(IntPtr hWndChild, IntPtr hWndNewParent);
}
