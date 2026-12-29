using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using BattleTech;
using CustomShops;
using PersistentMapClient;
using BattleTech.UI;
using HBS;
using UnityEngine;

namespace PersistentMapClient.shops
{
    class BlackMarketOnlineShop: OnlineShop
    {
        public new bool isBlackMarket = true;

        public override string Name => "Online BlackMarket";
        public override string TabText => RelatedFaction == null ? "ERROR_FACTION" : WarText.BlackMarket(RelatedFaction.Name);

        public Sprite internalSprite;
        public override bool Exists
        {
            get
            {
                if (Control.State.CurrentSystem == null || RelatedFaction == null)
                {
                    return false;
                }
                return Web.BlackMarketAvailable(Control.State.Sim, RelatedFaction);

            }
        }

        public override string ShopPanelImage
        {
            get
            {
                return SG_Stores_StoreImagePanel.BLACK_MARKET_ILLUSTRATION;
            }
        }

        protected override void FetchStock()
        {
            if (!Web.BlackMarketAvailable(Control.State.Sim, RelatedFaction))
            {
                inventory = new List<ShopDefItem>();
            }
            else
            {
                inventory = Web.GetShopForFaction(RelatedFaction, isBlackMarket);
                if (inventory == null)
                {
                    inventory = new List<ShopDefItem>();
                }
            }
            this.nextUpdate = DateTime.UtcNow.AddMinutes(this.updateAfterMinutesElapsed);
            this.needsRefresh = false;
        }

        public override bool Purshase(ShopDefItem item, int quantity)
        {
            bool ret = true;
            Fields.currentShopOwner = RelatedFaction;
            if (!Fields.shopItemsSold.ContainsKey(item.ID))
            {
				PersistentMapAPI.Domain.PurchasedItem pItem = new PersistentMapAPI.Domain.PurchasedItem();
                pItem.ID = item.ID;
                pItem.Count = quantity;
                pItem.Cost = UIControler.GetPrice(item) * quantity;
                pItem.TransactionId = PersistentMapClient.getBMarketId();
                pItem.remainingFunds = PersistentMapClient.companyStats.GetValue<int>("Funds");
                Fields.shopItemsSold.Add(item.ID, pItem);
            }
            else
            {
                Fields.shopItemsSold[item.ID].Count += quantity;
                Fields.shopItemsSold[item.ID].Cost += UIControler.GetPrice(item) * quantity;
                Fields.shopItemsSold[item.ID].remainingFunds = PersistentMapClient.companyStats.GetValue<int>("Funds");
            }
            try
            {
                if (Web.PostBuyItems(Fields.shopItemsSold, RelatedFaction, isBlackMarket))
                {
                    UIControler.DefaultPurshase(this, item, quantity);
                }
                else
                {
                    ret = false;
                }
            }
            catch (Exception e)
            {
                PersistentMapClient.Logger.LogError(e);
                ret = false;
            }
            Fields.shopItemsSold = new Dictionary<string, PersistentMapAPI.Domain.PurchasedItem>();
            needsRefresh = true;
            return ret;
        }
    }
}
