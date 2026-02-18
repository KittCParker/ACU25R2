using PX.Data;

namespace PX.Objects.Extensions.PaymentTransaction
{
	public abstract class AfterProcessingManager
	{
		public bool IsMassProcess { get; set; }

		public AfterProcessingManager()
		{

		}

		public virtual void RunAuthorizeActions(IBqlTable table, bool success)
		{
		}

		public virtual void RunIncreaseAuthorizedAmountActions(IBqlTable table, bool success)
		{
		}

		public virtual void RunCaptureActions(IBqlTable table, bool success)
		{
		}

		public virtual void RunPriorAuthorizedCaptureActions(IBqlTable table, bool success)
		{ 
		}

		public virtual void RunVoidActions(IBqlTable table, bool success)
		{
		}

		public virtual void RunCreditActions(IBqlTable table, bool success)
		{
		}

		public virtual void RunCaptureOnlyActions(IBqlTable table, bool success)
		{
		}

		public virtual void RunUnknownActions(IBqlTable table, bool success)
		{
		}

		public virtual bool CheckDocStateConsistency(IBqlTable table)
		{
			return true;
		}

		public abstract PXGraph GetGraph();

		public abstract void PersistData();
	}
}
