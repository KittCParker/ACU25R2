using PX.Commerce.Core;
using PX.Data;
using PX.Data.BQL;
using PX.Data.BQL.Fluent;
using PX.Objects.CA;
using PX.Objects.CS;
using System.Linq;

namespace PX.Commerce.Amazon.Amazon.Extension
{
	/// <summary>
	/// The graph extension of CATranEntry to handle editability of the <see cref="CAAdj.extRefNbr"/>.
	/// </summary>
	public sealed class CATranEntryExt : PXGraphExtension<CATranEntry>
	{
		/// <summary>
		/// Defines if the extension is active.
		/// </summary>
		/// <returns>True if the extension is active; otherwise - false.</returns>
		public static bool IsActive() { return PXAccess.FeatureInstalled<FeaturesSet.amazonIntegration>(); }

		protected void CAAdj_RowSelected(PXCache sender, PXRowSelectedEventArgs e, PXRowSelected base_Handler)
		{
			base_Handler?.Invoke(sender, e);

			if (!(e.Row is CAAdj cashTransaction))
				return;

			var syncDetails = SelectFrom<BCSyncDetail>.Where<BCSyncDetail.localID.IsEqual<@P.AsGuid>>.View
				.Select(this.Base, cashTransaction.NoteID)
				.FirstOrDefault();

			PXUIFieldAttribute.SetEnabled<CAAdj.extRefNbr>(sender, cashTransaction, syncDetails is null);
		}
	}
}
