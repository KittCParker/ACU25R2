using System;
using PX.Data;
using CommonServiceLocator;

namespace PX.Objects.CM.Extensions
{
	/// <summary>
	/// Extends <see cref="PXDBDecimalAttribute"/> by defaulting the precision property.
	/// Precision is taken from Base Currency that is configured on the Company level.
	/// </summary>
	public class PXDBBaseCuryAttribute : PXDBDecimalAttribute
	{
		public virtual bool TrySetPrecisionWithBranch { get; set; } = true;
		private string _BranchID = "BranchID";
		protected Type branchID;

		public PXDBBaseCuryAttribute() : base() { }

		public PXDBBaseCuryAttribute(Type branchID):base()
		{
			this.branchID = branchID;
		}

		protected override void _ensurePrecision(PXCache sender, object row)
		{
			if (branchID != null)
			{
				_Precision = CurrencyCollection.GetCurrency(
						PXAccess.GetBranch(
							(int?)GetSourceID(sender, row, branchID))?.BaseCuryID)?.DecimalPlaces;
			}

			if (branchID == null && TrySetPrecisionWithBranch)
			{
				int? dacBranchID = sender.GetValue(row, _BranchID) as int?;
				if (dacBranchID != null)
				{
					_Precision = CurrencyCollection.GetCurrency(
						PXAccess.GetBranch(dacBranchID)?.BaseCuryID)?.DecimalPlaces;
				}

				if(dacBranchID == null || _Precision == null)
				{
					_Precision = CurrencyCollection.GetCurrency(sender.Graph.Accessinfo.BaseCuryID)?.DecimalPlaces;
				}
			}

			if ( _Precision == null || (branchID == null && !TrySetPrecisionWithBranch))
			{
				_Precision = ServiceLocator.Current.GetInstance<Func<PXGraph, IPXCurrencyService>>()(sender.Graph).BaseDecimalPlaces();
			}
		}
		public override void CacheAttached(PXCache sender)
		{
			sender.SetAltered(_FieldName, true);
			base.CacheAttached(sender);
		}

		private object GetSourceID(PXCache sender, object row, Type field)
		{
			if (field == null) return null;
			if (field.DeclaringType == sender.GetItemType())
				return sender.GetValue(row, field.Name);
			PXCache source = sender.Graph.Caches[field.DeclaringType];
			return source.GetValue(source.Current, field.Name);
		}
	}
}
