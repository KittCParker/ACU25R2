using PX.Data;
using PX.Data.BQL;
using PX.Objects.Localizations.CA.Messages;
using static PX.Objects.Localizations.CA.CanadianVendor;

namespace PX.Objects.Localizations.CA
{
	public class T4ABoxListAttribute  : PXStringListAttribute
	{

		#region T4ABoxConstants

		public const string Box20 = "020";

		public const string Box28 = "028";

		public const string Box48 = "048";
		#endregion
		public T4ABoxListAttribute() :		
			base(new string[] { Box20, Box28, Box48 }, new string[] { T4AMessages.Box20, T4AMessages.Box28, T4AMessages.Box48 })
		{ }		
	}
}
