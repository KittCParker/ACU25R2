using System;
using PX.Data;
using PX.Objects.CM;
using PX.Objects.CS;

namespace PX.Objects.Portals
{
	public class CuryTextAttribute : PXEventSubscriberAttribute
	{
		#region State
		public virtual Type CuryID { get; set; }
		public virtual Type CuryInfoID { get; set; }

		public virtual string Symbol { get; set; }
		public virtual bool UseForeignCury { get; set; }
		public virtual bool UseCuryCode { get; set; }
		#endregion

		#region Ctor
		public CuryTextAttribute(
			Type curyID = null,
			bool useCuryCode = false,
			Type curyInfoId = null,
			bool useForeignCury = true)
		{
			this.CuryID = curyID;
			this.UseCuryCode = useCuryCode;
			this.CuryInfoID = curyInfoId;
			this.UseForeignCury = useForeignCury;
		}
		#endregion

		#region Implementation

		public override void CacheAttached(PXCache sender)
		{
			base.CacheAttached(sender);
			sender.Fields.Insert(sender.Fields.IndexOf(_FieldName) +1, TextField);
			sender.Graph.FieldSelecting.AddHandler(sender.GetItemType(), TextField, textFieldSelecting);
		}
		protected virtual string TextField => _FieldName + "_Text";

		protected virtual string GetCurrencySymbol(PXCache sender, object row)
		{
			string curyID = null;
			if (Symbol != null)
			{
				return Symbol;
			}
			else if (this.CuryInfoID != null)
			{
				PXCache cache = sender.Graph.Caches[this.CuryInfoID.DeclaringType];
				CurrencyInfo info = CurrencyInfoAttribute.GetCurrencyInfo(cache, CuryInfoID, sender == cache ? row : cache.Current);
				curyID = UseForeignCury ? info?.CuryID : info?.BaseCuryID;
			}
			else if (this.CuryID != null)
			{
				PXCache cache = sender.Graph.Caches[this.CuryID.DeclaringType]; 
				curyID = cache.GetValue(sender == cache ? row : cache.Current, this.CuryID.Name) as string;
			}
			return UseCuryCode? curyID : CurrencyCollection.GetCurrency(curyID)?.CurySymbol;
		}

		protected virtual void textFieldSelecting(PXCache sender, PXFieldSelectingEventArgs e)
		{
			if (!(sender.GetStateExt(e.Row, _FieldName) is PXDecimalState origState)) return;
			
			// Acuminator disable once PX1050 HardcodedStringInLocalizationMethod [Justification]
			// Acuminator disable once PX1051 NonLocalizableString [Justification]
			decimal value = origState.Value == null ? 0m : (decimal)origState.Value;
			string valueFormat = "N0" + origState.Precision;
			if (!UseCuryCode)
			{
				e.ReturnValue = string.Format("{2}{1}{0}", 
					Math.Abs(value).ToString(valueFormat), 
					GetCurrencySymbol(sender, e.Row),
					value < 0.0m ? "-": string.Empty);
			}
			else
			{
				e.ReturnValue = $"{value.ToString(valueFormat)} {GetCurrencySymbol(sender, e.Row)}";
			}
			
			
			if (_AttributeLevel == PXAttributeLevel.Item || e.IsAltered)
			{
				PXStringState state = (PXStringState)PXStringState.CreateInstance(e.ReturnState, 100, true, TextField, false, null, null, null, null, null, null);
				state.DisplayName = origState.DisplayName;
				state.Required = false;
				state.Enabled = false;
				state.Visible = origState.Visible;
				e.ReturnState = state;
			}
		}
		#endregion


	}
}
