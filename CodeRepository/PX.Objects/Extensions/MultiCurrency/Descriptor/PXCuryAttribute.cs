using CommonServiceLocator;
using PX.Data;
using System;
using System.Collections.Generic;

namespace PX.Objects.CM.Extensions
{
	/// <summary>
	/// Extends <see cref="PXDecimalAttribute"/> by defaulting the precision property.
	/// Precision is taken from given Currency.
	/// </summary>
	/// <remarks>This is a NON-DB attribute. Use it for calculated fields that are not storred in database.</remarks>
	public class PXCuryAttribute : PXDecimalAttribute
	{
		protected readonly Type sourceCuryID;

		protected Dictionary<long, string> _matches;

		public PXCuryAttribute(Type CuryIDType)
			: base(CurrencyCollection.CombiteSearchPrecision(CuryIDType))
		{
			sourceCuryID = CuryIDType;
		}

		public override void CacheAttached(PXCache sender)
		{
			sender.SetAltered(_FieldName, true);
			base.CacheAttached(sender);
		}

		protected override void _ensurePrecision(PXCache sender, object row)
		{
			_Precision = ServiceLocator.Current.GetInstance<Func<PXGraph, IPXCurrencyService>>()(sender.Graph).CuryDecimalPlaces(GetCuryID(sender, row));
		}

		private string GetCuryID(PXCache sender, object row)
		{
			if (sourceCuryID.DeclaringType == null)
				return null;

			bool sameType = sourceCuryID.DeclaringType.IsAssignableFrom(sender.GetItemType());

			PXCache cache = sameType
				? sender
				: sender.Graph.Caches[sourceCuryID.DeclaringType];

			object source = sameType
				? row
				: cache.Current;

			return (string)cache.GetValue(source, sourceCuryID.Name);
		}
	}
}
