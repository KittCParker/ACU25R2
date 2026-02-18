using PX.Data;
using PX.Objects.CS;

namespace PX.Objects.PM
{
	public class ProgressWorksheetAutoNumberAttribute : AutoNumberAttribute
	{
		public ProgressWorksheetAutoNumberAttribute() : base(typeof(PMSetup.progressWorksheetNumbering), typeof(AccessInfo.businessDate)) { }

		public bool Disable { get; set; }

		public static void DisableAutonumbiring(PXCache cache)
		{
			foreach (PXEventSubscriberAttribute attr in cache.GetAttributesReadonly<PMProgressWorksheet.refNbr>())
			{
				if (attr is ProgressWorksheetAutoNumberAttribute)
				{
					((ProgressWorksheetAutoNumberAttribute)attr).Disable = true;
					((ProgressWorksheetAutoNumberAttribute)attr).UserNumbering = true;
				}
			}
		}

		protected override string GetNewNumberSymbol(string numberingID)
		{
			if (Disable)
				return NullString;

			return base.GetNewNumberSymbol(numberingID);
		}
	}
}
