using Engine.Framework;
using Protocol.Actions;
using Application.Game.Queries;
using Basis.CDB;
using Protocol.Entities;
using RoomServer;

namespace Application.Game.Entities
{
	public partial class UserTask
	{
		public void OnMessage(INotifier notifier, CancelPurchase msg)
		{
			CancelPurchaseQuery query = new CancelPurchaseQuery();

			query.i_PurchaseId = msg.PurchaseId;
			query.i_PlayerId = Player.Id;
			query.i_CancelReason = msg.Reason;

			query.ExecuteAsync(this, () =>
			{
				this.Player.PurchasingId = 0;
				notifier.Response(msg);
			});
		}

	}
}