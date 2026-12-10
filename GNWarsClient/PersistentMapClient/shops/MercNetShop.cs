//using System;
//using System.Collections.Generic;
//using System.Linq;
//using System.Text;
//using System.Threading.Tasks;
//using BattleTech;
//using CustomShops;
//using PersistentMapClient;
//using BattleTech.UI;
//using HBS;
//using UnityEngine;
//using PersistentMapAPI.Domain;

//namespace PersistentMapClient.shops
//{
//    class MercNetShop: OnlineShop
//    {
//        public new bool isBlackMarket = false;

//        public override string Name => "MercNet Shop";
//        public override string TabText => "MercNet";
//        private readonly string MrbcFaction = "MRBCPool";

//        public Sprite internalSprite;
//        public override bool Exists
//        {
//            get
//            {
//                if (Control.State.CurrentSystem == null)
//                {
//                    return false;
//                }
//                PMSystem system = Fields.currentMap.starsystems.FirstOrDefault(x => x.name.Equals(Control.State.CurrentSystem.Name));
//                if (system == null)
//                {
//                    return false;
//                }

//                return system.hasMercShop() && Web.MercNetEnabled();

//            }
//        }
        
//        public override void RefreshShop()
//        {
//            if (!Web.MercNetEnabled())
//            {
//                inventory = new List<ShopDefItem>();
//            }
//            else
//            {
//                inventory = Web.GetShopForFaction(MrbcFaction, isBlackMarket);
//                if (inventory == null)
//                {
//                    inventory = new List<ShopDefItem>();
//                }
//            }
//            this.nextUpdate = DateTime.UtcNow.AddMinutes(this.updateAfterMinutesElapsed);
//            this.needsRefresh = false;
//        }

//        public override bool Purshase(ShopDefItem item, int quantity)
//        {
//            bool ret = true;
//            Fields.currentShopOwner = RelatedFaction;
//            if (!Fields.shopItemsSold.ContainsKey(item.ID))
//            {
//                PurchasedItem pItem = new PurchasedItem();
//                pItem.ID = item.ID;
//                pItem.Count = quantity;
//                pItem.Cost = UIControler.GetPrice(item) * quantity;
//                pItem.TransactionId = PersistentMapClient.getBMarketId();
//                pItem.remainingFunds = PersistentMapClient.companyStats.GetValue<int>("Funds");
//                Fields.shopItemsSold.Add(item.ID, pItem);
//            }
//            else
//            {
//                Fields.shopItemsSold[item.ID].Count += quantity;
//                Fields.shopItemsSold[item.ID].Cost += UIControler.GetPrice(item) * quantity;
//                Fields.shopItemsSold[item.ID].remainingFunds = PersistentMapClient.companyStats.GetValue<int>("Funds");
//            }
//            try
//            {
//                if (Web.PostBuyItems(Fields.shopItemsSold, MrbcFaction, isBlackMarket))
//                {
//                    UIControler.DefaultPurshase(this, item, quantity);
//                }
//                else
//                {
//                    ret = false;
//                }
//            }
//            catch (Exception e)
//            {
//                PersistentMapClient.Logger.LogError(e);
//                ret = false;
//            }
//            Fields.shopItemsSold = new Dictionary<string, PurchasedItem>();
//            needsRefresh = true;
//            return ret;
//        }
//    }
//}