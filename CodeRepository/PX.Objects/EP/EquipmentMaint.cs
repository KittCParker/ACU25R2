using PX.Data;
using PX.Objects.CR;
using PX.Objects.CS;
using PX.Objects.PM;

namespace PX.Objects.EP
{
	public class EquipmentMaint : PXGraph<EquipmentMaint, EPEquipment>
	{
		#region DAC Attributes Override

		[PXDBIdentity]
		protected virtual void _(Events.CacheAttached<EPEquipment.equipmentID> _) {}

		[PXDBString(15, IsKey = true, IsUnicode = true)]
		[PXDefault]
		[PXUIField(DisplayName = "Equipment ID")]
		[PXSelector(typeof(Search<EPEquipment.equipmentCD>),
			typeof(EPEquipment.equipmentCD), typeof(EPEquipment.description), typeof(EPEquipment.isActive))]
		protected virtual void _(Events.CacheAttached<EPEquipment.equipmentCD> _) {}

		#endregion

		#region Views/Selects

		public PXSelect<EPEquipment> Equipment;
		public PXSelect<EPEquipment, Where<EPEquipment.equipmentID, Equal<Current<EPEquipment.equipmentID>>>> EquipmentProperties;
		public PXSelectJoin<EPEquipmentRate, InnerJoin<PMProject, On<PMProject.contractID, Equal<EPEquipmentRate.projectID>>>, Where<EPEquipmentRate.equipmentID, Equal<Current<EPEquipment.equipmentID>>>> Rates;

		[PXViewName(Messages.EquipmentAnswers)]
		public CRAttributeList<EPEquipment> Answers;

		#endregion

		protected virtual void _(Events.RowSelected<EPEquipment> e)
		{
			Rates.AllowSelect = PXAccess.FeatureInstalled<FeaturesSet.projectAccounting>();
		}

		protected virtual void _(Events.RowDeleting<EPEquipment> e)
		{
			if (e.Row == null)
				return;

			EPEquipmentTimeCard releasedEquipmentTimecard = PXSelect<EPEquipmentTimeCard,
				Where<EPEquipmentTimeCard.equipmentID, Equal<Required<EPEquipmentTimeCard.equipmentID>>>>
					.SelectSingleBound(this, null, e.Row.EquipmentID);

			if (releasedEquipmentTimecard != null)
			{
				e.Cancel = true;

				throw new PXException(PXMessages.LocalizeFormatNoPrefix(Messages.CannotDeleteEquipmentRecord,
					e.Row.EquipmentCD?.Trim(), releasedEquipmentTimecard.TimeCardCD?.Trim()));
			}
		}

		protected virtual void _(Events.FieldUpdated<EPEquipment.runRateItemID> e)
		{
			e.Cache.SetDefaultExt<EPEquipment.runRate>(e.Row);
		}

		protected virtual void _(Events.FieldUpdated<EPEquipment.setupRateItemID> e)
		{
			e.Cache.SetDefaultExt<EPEquipment.setupRate>(e.Row);
		}

		protected virtual void _(Events.FieldUpdated<EPEquipment.suspendRateItemID> e)
		{
			e.Cache.SetDefaultExt<EPEquipment.suspendRate>(e.Row);
		}
	}
}
