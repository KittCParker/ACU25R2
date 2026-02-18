using PX.AddressValidator;
using PX.CCProcessingBase.Attributes;
using PX.Data;
using PX.Objects.CR.Services;
using PX.Objects.CS;
using System;
using System.Collections.Generic;
using Messages = PX.Objects.CR.Messages;
using System.Net;

namespace PX.AddressLookup
{
	[PXDisplayTypeName("Azure Maps", typeof(FeaturesSet.addressLookup))]

	public class AzureAddressLookup : IAddressLookupService
	{
		public static class AzureAutosuggestReponseStatus
		{
			public const string OK = "OK";
		}

		public static readonly string AddressValidatorID = "AzureAddressLookup";
		#region Properties
		protected string ApiKey { get; set; }
		protected string Country { get; set; }
		protected string Url { get; set; }
		protected string Path { get; set; }
		#endregion

		#region IAddressConnectedService
		public virtual void Initialize(IEnumerable<IAddressValidatorSetting> settings)
		{
			foreach (IAddressValidatorSetting setting in settings)
			{
				if ("API_KEY".Equals(setting.SettingID, StringComparison.InvariantCultureIgnoreCase))
				{
					ApiKey = setting.Value;
				}
				if ("COUNTRY".Equals(setting.SettingID, StringComparison.InvariantCultureIgnoreCase))
				{
					if (string.IsNullOrEmpty(setting.Value))
					{
						Country = "\'\'";
					} else
					{
						char[] charsToTrim = { ' ', '"', '\'' };
						Country = string.Format("\'{0}\'", setting.Value.Trim(charsToTrim));
					}
				}
				if ("URL".Equals(setting.SettingID, StringComparison.InvariantCultureIgnoreCase))
				{
					Url = setting.Value;
				}
				if ("PATH".Equals(setting.SettingID, StringComparison.InvariantCultureIgnoreCase))
				{
					Path = setting.Value;
				}
			}
		}

		public virtual PingResult Ping()
		{
			List<string> messages = new List<string>();
			bool responseStatus = true;

			string url = string.Format("https://atlas.microsoft.com/search/fuzzy/xml?&query=Acumatica&subscription-key={0}", ApiKey);
			HttpWebResponse response = HttpWebRequest.Create(url).GetResponse() as HttpWebResponse;
			if (response == null)
			{
				responseStatus = false;
				messages.Add("");
				messages.Add(Messages.AutocompleteServiceTestFailed);
				messages.Add(url);
			}
			else if (response.StatusCode.ToString() != AzureAutosuggestReponseStatus.OK)
			{
				responseStatus = false;
				messages.Add("");
				messages.Add(string.Format("{0}-{1}", response.StatusCode, response.StatusDescription));
			}
			PingResult result = new PingResult
			{
				IsSuccess = responseStatus,
				Messages = messages.ToArray()
			};
			return result;
		}

		public virtual IAddressValidatorSetting[] DefaultSettings
		{
			get
			{
				IAddressValidatorSetting[] settings = new IAddressValidatorSetting[]
				{
					new AddressValidatorSetting(
						AddressValidatorID,
						"API_KEY",
						1,
						"API Key",
						"",
						AddressValidatorSettingControlType.Password),
					new AddressValidatorSetting(
							AddressValidatorID,
							"COUNTRY",
							2,
							"Country restriction",
							"US", 
							AddressValidatorSettingControlType.SingleCountryISO),
					new AddressValidatorSetting(
							AddressValidatorID,
							"URL",
							3,
							"URL",
							"https://atlas.microsoft.com/sdk/javascript/service/2/atlas-service.min.js",
							AddressValidatorSettingControlType.Text),
					new AddressValidatorSetting(
							AddressValidatorID,
							"PATH",
							4,
							"PATH",
							"./map-api/azure-api",
							AddressValidatorSettingControlType.Text)
				};
				return settings;
			}
		}
		#endregion

		#region IAddressLookupService
		public string GetClientScript(PXGraph graph)
		{
			string language = "";
			if (string.IsNullOrEmpty(graph?.Culture?.TwoLetterISOLanguageName) == false)
			{
				language = graph.Culture.TwoLetterISOLanguageName;
			}
			string sScript = string.Format("<script type='text/javascript'>  var countryCodeSettings = {0}; var subscriptionKey = '{1}'; var language = '{2}'; </script>\n", Country, ApiKey, language);
			sScript +=
					@"<script src=""https://atlas.microsoft.com/sdk/javascript/service/2/atlas-service.min.js""></script>" +
					@"<link href=""../../Scripts/AddressLookup/jquery-ui.min.css"" rel=""stylesheet"">" +
					@"<script src=""../../Scripts/AddressLookup/jquery-ui.min.js""></script>" +
					@"<link href=""https://atlas.microsoft.com/sdk/javascript/mapcontrol/3/atlas.min.css"" rel=""stylesheet"" />" +
					@"<script src=""https://atlas.microsoft.com/sdk/javascript/mapcontrol/3/atlas.min.js""></script>" +
					@"<script type=""text/javascript"" src=""../../Scripts/AddressLookup/AzureMapsAPI.js"" async defer></script>";
			return sScript;
		}
		#endregion
	}
}
