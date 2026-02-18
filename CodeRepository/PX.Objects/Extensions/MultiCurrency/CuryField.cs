using PX.Data;
using PX.Objects.CM.Extensions;
using System.Linq;

namespace PX.Objects.Extensions.MultiCurrency
{
	public class CuryField
	{
		private readonly ICurrencyAttribute PXCurrencyAttr;
		public string CuryName => PXCurrencyAttr.FieldName;
		public string BaseName => PXCurrencyAttr.ResultField?.Name;

		private bool _ForceBaseCalc = false;
		public bool BaseCalc
		{
			get => _ForceBaseCalc || PXCurrencyAttr.BaseCalc;
			set => _ForceBaseCalc = value;
		}

		public string CuryInfoIDName => PXCurrencyAttr.KeyField?.Name;
		public int? CustomPrecision => PXCurrencyAttr.CustomPrecision;

		public CuryField(ICurrencyAttribute PXCurrencyAttr)
		{
			this.PXCurrencyAttr = PXCurrencyAttr;
		}

		public override string ToString()
		{
			return string.Join(" : ", CuryName, BaseName, CuryInfoIDName);
		}

		public virtual void RecalculateFieldBaseValue(PXCache sender, object row, object curyValue, CurrencyInfo curyInfo, bool? baseCalc = null)
		{
			if (string.IsNullOrEmpty(BaseName) || !(baseCalc ?? BaseCalc)) return;
			if (curyValue == null)
			{
				sender.SetValue(row, BaseName, curyValue);
			}
			else
			{
				if (curyInfo != null && curyInfo.CuryRate != null && curyInfo.BaseCalc == true)
				{
					curyValue = curyInfo.CuryConvBase((decimal)curyValue, CustomPrecision ?? curyInfo.BasePrecision);
					sender.RaiseFieldUpdating(BaseName, row, ref curyValue);
					sender.SetValue(row, BaseName, curyValue);
				}
				else if (curyInfo == null || curyInfo.BaseCalc == true)
				{
					sender.RaiseFieldUpdating(BaseName, row, ref curyValue);
					sender.SetValue(row, BaseName, curyValue);
				}
			}
		}

		public static void SubscribeSimpleCopying(PXCache cache)
		{
			foreach (CuryField field in cache.GetAttributesReadonly(null).OfType<ICurrencyAttribute>().Select(_ => new CuryField(_)))
			{
				cache.Graph.FieldDefaulting.AddHandler(cache.GetItemType(), field.BaseName, (s, e) => e.NewValue = 0m);
				cache.Graph.FieldVerifying.AddHandler(cache.GetItemType(), field.CuryName, field.SimpleCopying);
			}
		}

		private void SimpleCopying(PXCache pXCache, PXFieldVerifyingEventArgs e)
		{
			// Acuminator disable once PX1047 RowChangesInEventHandlersForbiddenForArgs [Insert a new CuryInfo]
			pXCache.SetValue(e.Row, BaseName, e.NewValue);
		}

		internal void SetBaseCuryValueAsReturnState(PXCache sender, PXFieldSelectingEventArgs e)
		{
			e.ReturnValue = sender.GetValue(e.Row, BaseName);
			var curyHost = sender.Graph.FindImplementation<ICurrencyHost>();
			if (CM.PXCurrencyAttribute.IsNullOrEmpty(e.ReturnValue as decimal?) && curyHost != null)
			{
				object curyValue = sender.GetValue(e.Row, CuryName);
				CurrencyInfo curyInfo = curyHost.GetCurrencyInfo(sender, e.Row, CuryInfoIDName);

				RecalculateFieldBaseValue(sender, e.Row, curyValue, curyInfo, true);
				e.ReturnValue = sender.GetValue(e.Row, BaseName);
			}

			if (e.IsAltered)
			{
				e.ReturnState = PXFieldState.CreateInstance(e.ReturnState, null, enabled: false);
			}
		}
	}
}
