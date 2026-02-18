using System;
using PX.Data;
using PX.Web.UI;

namespace PX.Objects.CR
{
	// Acuminator disable once PX1016 ExtensionDoesNotDeclareIsActiveMethod extension should be constantly active
	[Serializable]
	public sealed class CRActivityPinCacheExtension : PXCacheExtension<CRActivity>
	{
		#region IsPinned
		public abstract class isPinned : PX.Data.BQL.BqlString.Field<isPinned>
		{
			public static string Pinned = Sprite.Ac.GetFullUrl(Sprite.Ac.Pin);
			public static string Unpinned = Sprite.Control.GetFullUrl(Sprite.Control.Empty);
		}

		[PXDBCustomImage(HeaderImage = (Sprite.AliasAc + "@" + Sprite.Ac.Pin))]
		[PXUIField(DisplayName = "Is Pinned", IsReadOnly = true, Visible = false)]
		public string IsPinned { get; set; }
		#endregion
	}
}
