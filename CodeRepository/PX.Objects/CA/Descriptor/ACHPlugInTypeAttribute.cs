using System;
using System.Collections;
using System.Collections.Generic;

namespace PX.Objects.CA
{
	public class ACHPlugInTypeAttribute : PXProviderTypeSelectorAttribute
	{
		public static string USACHPlugInType = "PX.ACHPlugIn.ACHPlugIn";

		private static Type[] _interfaces = { typeof(PX.ACHPlugInBase.IACHPlugIn) };

		public ACHPlugInTypeAttribute() : base(_interfaces)
		{ }

		public static IEnumerable<ProviderRec> GetPlugIns()
		{
			var records = PXProviderTypeSelectorAttribute.GetProviderRecs(_interfaces);
			return records;
		}

		protected override IEnumerable GetRecords()
		{
			return GetPlugIns();
		}
	}
}
