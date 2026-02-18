using PX.Data;
using PX.Data.BQL;
using PX.Objects.CS;
using PX.Objects.PO;
using Messages = PX.Objects.CN.Subcontracts.AP.Descriptor.Messages.Subcontract;

namespace PX.Objects.CN.Subcontracts.AP.CacheExtensions
{
	///<inheritdoc cref="POLineS"/>
	public sealed class POLineSExt : PXCacheExtension<POLineS>
	{
		public static bool IsActive()
			=> PXAccess.FeatureInstalled<FeaturesSet.construction>()
			   && PXAccess.FeatureInstalled<FeaturesSet.projectRelatedDocumentsRecognition>();

		#region Subcontract Nbr

		/// <summary>
		/// The subcontract number.
		/// </summary>
		[PXString]
		[PXUIField(DisplayName = Messages.SubcontractNumber)]
		public string SubcontractNbr => Base.OrderType == POOrderType.RegularSubcontract
				? Base.OrderNbr : null;

		public abstract class subcontractNbr : BqlString.Field<subcontractNbr>
		{
		}

		#endregion 
	}
}
