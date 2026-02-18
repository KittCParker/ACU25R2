using System;
using PX.Data;

namespace PX.Objects.Common.GraphExtensions.Abstract.DAC
{
    public class Document: PXMappedCacheExtension
    {
        #region BranchID
        /// <exclude />
        public abstract class branchID : IBqlField
        {
        }

        public virtual int? BranchID { get; set; }
        #endregion
        #region HeaderDocDate
        /// <exclude />
        public abstract class headerDocDate : IBqlField
        {
        }

        public virtual DateTime? HeaderDocDate { get; set; }
        #endregion
        #region HeaderTranPeriodID
        /// <exclude />
        public abstract class headerTranPeriodID : IBqlField
        {
        }

        public virtual string HeaderTranPeriodID { get; set; }
		#endregion
		#region HeaderFinPeriodID
		/// <exclude />
		public abstract class headerFinPeriodID : IBqlField
		{
		}

		public virtual string HeaderFinPeriodID { get; set; }
		#endregion
	}
}
