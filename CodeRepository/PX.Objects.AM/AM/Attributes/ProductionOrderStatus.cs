using PX.Data;
using System;

namespace PX.Objects.AM.Attributes
{
    /// <summary>
    /// Production order statuses
    /// </summary>
    public class ProductionOrderStatus
    {
        /// <summary>
        /// Planned = P (New order default)
        /// </summary>
        public const string Planned = "P";
        /// <summary>
        /// Released = R
        /// </summary>
        public const string Released = "R";
        /// <summary>
        /// InProcess = I
        /// </summary>
        public const string InProcess = "I";
        /// <summary>
        /// Hold = H
        /// Status is not set in DB when order is placed on hold. Used for inquiry displays
        /// </summary>
        public const string Hold = "H";
        /// <summary>
        /// Cancel = X
        /// </summary>
        public const string Cancel = "X";
        /// <summary>
        /// Completed = M
        /// </summary>
        public const string Completed = "M";
		/// <summary>
		/// Locked = L
		/// </summary>
		public const string Locked = "L";
		/// <summary>
		/// Closed = C
		/// </summary>
		public const string Closed = "C";
		/// <summary>
		/// Description/labels for identifiers
		/// </summary>/// 

        public class ListAttribute : PXStringListAttribute
        {
            public ListAttribute()
                : base(
                    new string[] {
						Planned,
						Released,
						InProcess,
						Hold,
						Cancel,
						Completed,
						Closed,
						Locked},
                    new string[] {
                        Messages.Planned, 
                        Messages.Released, 
                        Messages.InProcess,
						Messages.Hold,
                        Messages.Canceled,
                        Messages.Completed,
                        Messages.Closed,
						Messages.Locked}) {}
        }

		#region METHODS

		/// <summary>
		/// Returns the production status description/label from the status single letter ID
		/// </summary>
		/// <param name="statusID">single letter status ID</param>
		/// <returns>Production description/label</returns>
		[Obsolete("This method is obsolete. Use GetStatusDescription(PXCache, string statusID) instead.")]
		public static string GetStatusDescription(string statusID)
        {
			switch (statusID)
			{
				case Planned:
					return Messages.GetLocal(Messages.Planned);
				case Released:
					return Messages.GetLocal(Messages.Release);
				case InProcess:
					return Messages.GetLocal(Messages.InProcess);
				case Hold:
					return Messages.GetLocal(Messages.Hold);
				case Cancel:
					return Messages.GetLocal(Messages.Canceled);
				case Completed:
					return Messages.GetLocal(Messages.Completed);
				case Closed:
					return Messages.GetLocal(Messages.Closed);
				case Locked:
					return Messages.GetLocal(Messages.Locked);
			}

			return Messages.GetLocal(Messages.Unknown);
		}

		/// <summary>
		/// Retrieves the localized description for a given production status identifier.
		/// </summary>
		/// <param name="cache">The cache object used to access metadata and localized labels.</param>
		/// <param name="statusID">The identifier of the production status for which the description is retrieved.</param>
		/// <returns>A string containing the localized description of the specified production status. Returns an empty string if the
		/// status identifier is not found or cannot be localized.</returns>
        public static string GetStatusDescription(PXCache cache, string statusID)
        {
			switch (statusID)
			{
				case Planned:
					return Messages.GetLocal(Messages.Planned);
				case Released:
					return Messages.GetLocal(Messages.Release);
				case InProcess:
					return Messages.GetLocal(Messages.InProcess);
				case Hold:
					return Messages.GetLocal(Messages.Hold);
				case Cancel:
					return Messages.GetLocal(Messages.Canceled);
				case Completed:
					return Messages.GetLocal(Messages.Completed);
				case Closed:
					return Messages.GetLocal(Messages.Closed);
				case Locked:
					return Messages.GetLocal(Messages.Locked);
			}
			return ListAttribute.GetLocalizedLabel<AMProdItem.statusID>(cache, null, statusID);
		}
        #endregion
        
        public class planned : PX.Data.BQL.BqlString.Constant<planned>
        {
            public planned() : base(Planned) { ;}
        }
        public class released : PX.Data.BQL.BqlString.Constant<released>
        {
            public released() : base(Released) { ;}
        }
        public class inProcess : PX.Data.BQL.BqlString.Constant<inProcess>
        {
            public inProcess() : base(InProcess) { ;}
        }
        public class hold : PX.Data.BQL.BqlString.Constant<hold>
        {
            public hold() : base(Hold) { ;}
        }
        public class cancel : PX.Data.BQL.BqlString.Constant<cancel>
        {
            public cancel() : base(Cancel) { ;}
        }
        public class completed : PX.Data.BQL.BqlString.Constant<completed>
        {
            public completed() : base(Completed) { ;}
        }
        public class closed : PX.Data.BQL.BqlString.Constant<closed>
        {
            public closed() : base(Closed) { ;}
        }
		public class locked : PX.Data.BQL.BqlString.Constant<locked>
		{
			public locked() : base(Locked) {; }
		}
	}
}
