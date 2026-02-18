using PX.Data;
using PX.Objects.CS;
using PX.Objects.IN;


namespace PX.Objects.Localizations.CA
{
	public class INItemClassMaintCAExt : PXGraphExtension<INItemClassMaint>
	{
		#region IsActive

		public static bool IsActive()
		{
			return PXAccess.FeatureInstalled<FeaturesSet.canadianLocalization>();
		}

		#endregion

		protected virtual void _(Events.RowSelected<INItemClass> e)
		{
			if (e.Row == null)
			{
				return;
			}

			PXUIFieldAttribute.SetVisible<INItemClassExt.t5018Service>(Base.itemclass.Cache, null, (bool)!e.Row.StkItem);
			PXUIFieldAttribute.SetEnabled<INItemClassExt.t5018Service>(Base.itemclass.Cache, null, (bool)!e.Row.StkItem);
		}

		protected virtual void _(Events.FieldUpdated<INItemClass, INItemClass.stkItem> e)
		{
			if (e.Row == null || e.NewValue == null) return;

			e.Cache.SetValueExt<INItemClassExt.t5018Service>(e.Row, false);
		}
	}
}
