using PX.Data;
using System;
using PX.Data.ReferentialIntegrity.Attributes;
using PX.Objects.CM.Extensions;

namespace PX.Objects.FS
{
    [Serializable]
    [PXPrimaryGraph(typeof(ServiceOrderEntry))]
    [PXBreakInheritance]
    [PXProjection(typeof(Select<FSSODet>), Persistent = false)]
    public class FSSODetEmployee : FSSODet
    {
        #region Keys
        public new class PK : PrimaryKeyOf<FSSODetEmployee>.By<srvOrdType, refNbr, lineNbr>
        {
            public static FSSODetEmployee Find(PXGraph graph, string srvOrdType, string refNbr, int? lineNbr, PKFindOptions options = PKFindOptions.None) => FindBy(graph, srvOrdType, refNbr, lineNbr, options);
        }
        #endregion

        public new abstract class sOID : PX.Data.BQL.BqlInt.Field<sOID> { }

        public new abstract class sODetID : PX.Data.BQL.BqlInt.Field<sODetID> { }

        public new abstract class lineRef : PX.Data.BQL.BqlString.Field<lineRef> { }

		#region CuryInfoID
		public new abstract class curyInfoID : PX.Data.BQL.BqlLong.Field<curyInfoID> { }

		/// <summary>
		/// The identifier of the exchange rate record.
		/// </summary>
		/// <value>
		/// Corresponds to the <see cref="CurrencyInfo.CuryInfoID"/> field.
		/// </value>
		[PXDBLong]
		[CurrencyInfo(typeof(FSSODet.curyInfoID))]
		public override Int64? CuryInfoID { get; set; }
		#endregion
	}
}
