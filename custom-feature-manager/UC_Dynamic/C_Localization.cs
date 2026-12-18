using System;
using System.Globalization;
using System.Windows;

namespace UC_Dynamic;

public static class C_Localization
{
	public static string GetCurrentUILanguageResourceName()
	{
		int lCID = CultureInfo.CurrentUICulture.LCID;
		string[] array = CultureInfo.CurrentUICulture.Name.Split('-');
		string result = "Resource_en-US";
		if (array == null || array.Length < 1)
		{
			return result;
		}
		if ("zh" != array[0])
		{
			switch (array[0])
			{
			case "de":
			case "es":
			case "fr":
			case "it":
			case "ja":
			case "ko":
			case "nl":
			case "pl":
			case "pt":
			case "tr":
			case "ru":
				result = "Resource_" + array[0];
				break;
			}
		}
		else if (array.Length > 1)
		{
			result = ((!(array[1] == "TW") && !(array[1] == "Hant") && !(array[1] == "HK") && !(array[1] == "MO") && !(array[1] == "CHT")) ? "Resource_zh-CN" : "Resource_zh-TW");
		}
		return result;
	}

	public static void ChangeToSelectedLanguage(string LanguageResourceName, FrameworkElement frameworkElement)
	{
		string text = "Resource_en-US";
		try
		{
			foreach (ResourceDictionary mergedDictionary in frameworkElement.Resources.MergedDictionaries)
			{
				mergedDictionary.Source = new Uri("Language/" + LanguageResourceName + ".xaml", UriKind.Relative);
				if (mergedDictionary.Source.AbsolutePath.Contains(text))
				{
					string absoluteUri = mergedDictionary.Source.AbsoluteUri;
					try
					{
						mergedDictionary.Source = new Uri(mergedDictionary.Source.AbsoluteUri.Replace(text, LanguageResourceName));
						break;
					}
					catch (Exception)
					{
						mergedDictionary.Source = new Uri(absoluteUri, UriKind.Relative);
						break;
					}
				}
			}
		}
		catch (Exception ex2)
		{
			Console.WriteLine("Change language failed. " + ex2.Message);
		}
	}
}
