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
    class OnlineShop: IShopDescriptor, IListShop, IFillWidgetFromFaction, ISpriteIcon, ICustomDiscount, IDefaultPrice, ICustomPurshase, ISellShop, IForceRefresh
    {
        protected int updateAfterMinutesElapsed = 15;
        protected DateTime nextUpdate = DateTime.UtcNow;
        public bool needsRefresh = false;
        public int SellPriority => 1;

        public virtual FactionValue RelatedFaction => Control.State.CurrentSystem.OwnerValue;

        public bool isBlackMarket = false;

        public int SortOrder => Control.Settings.FactionShopPriority;
        public bool RefreshOnSystemChange => true;
        public bool RefreshOnMonthChange => false;
        public bool RefreshOnOwnerChange => true;
        public virtual bool Exists
        {
            get
            {
                if (Control.State?.CurrentSystem == null || RelatedFaction == null)
                {
                    return false;
                }

                // The factory shop on a planet, while the economy is open. It used to appear unconditionally, which
                // made it the one shop a player could actually reach - and its purchase goes to a route that is
                // commented out until the economy is redesigned, so buying took the money and delivered nothing.
                if (Control.State?.CurrentSystem?.Name == "Terra")
                    return Web.EconomyEnabled();

                return Web.FactionMarketAvailable(Control.State.Sim, RelatedFaction);
            }
        }

        public bool CanUse => Exists;

        public virtual string Name => "Online";
        public virtual string TabText 
        {
            get
            {
                try
                {
                    return Control.State?.CurrentSystem?.Name == "Terra" ? WarText.Factory : (RelatedFaction == null ? "ERROR_FACTION" : WarText.FactionShop(RelatedFaction.Name));
                }
                catch
                {
                    return WarText.Online;
                }
            }
        }

        protected List<ShopDefItem> inventory = new List<ShopDefItem>();

        public virtual string ShopPanelImage
        {
            get
            {
                if (RelatedFaction == null)
                    return SG_Stores_StoreImagePanel.BLACK_MARKET_ILLUSTRATION;

                return string.IsNullOrEmpty(RelatedFaction.FactionDef.storePanelImage) ?
                    SG_Stores_StoreImagePanel.BLACK_MARKET_ILLUSTRATION :
                    RelatedFaction.FactionDef.storePanelImage;
            }
        }

        public virtual Sprite Sprite
        {
            get
            {
                if (!Exists)
                    return null;

                var owner = RelatedFaction;
                if (owner == null)
                    return null;

                return owner.FactionDef.GetSprite();
            }
        }

        public Color IconColor
        {
            get
            {
                if (!Exists)
                    return Color.white;
                var owner = RelatedFaction;
                if (owner == null)
                    return Color.white; // LazySingletonBehavior<UIManager>.Instance.UILookAndColorConstants.FactionStoreColor.color;
                return Color.white; //owner.FactionDef.GetFactionStoreColor(out var color) ? color : LazySingletonBehavior<UIManager>.Instance.UILookAndColorConstants.FactionStoreColor.color;
            }
        }
        public Color ShopColor
        {
            get
            {
                if (!Exists)
                    return LazySingletonBehavior<UIManager>.Instance.UILookAndColorConstants.FactionStoreColor.color;
                var owner = Control.State.CurrentSystem.Def.FactionShopOwnerValue;
                if (owner == null)
                    return LazySingletonBehavior<UIManager>.Instance.UILookAndColorConstants.FactionStoreColor.color;
                return owner.FactionDef.GetFactionStoreColor(out var color) ? color : LazySingletonBehavior<UIManager>.Instance.UILookAndColorConstants.FactionStoreColor.color;
            }
        }

        private int refreshing;
        private string stockOf;

        /// <summary>
        /// CustomShops calls this on the game's thread when a save loads and on every arrival, and the star map did too:
        /// each call waited on the war server with the game frozen (0.8 s of the 1 Dec 2026 load profile). On the game's
        /// thread the stock is now fetched by a worker, and until it lands the shop shows nothing rather than another
        /// world's stock. After a purchase (needsRefresh) the new stock is still fetched before the list is drawn again.
        /// </summary>
        public void RefreshShop()
        {
            if (this.needsRefresh || !PersistentMapClient.OnMainThread) { FetchStock(); return; }
            string system = Control.State?.CurrentSystem?.Name;
            if (system != stockOf) { inventory = new List<ShopDefItem>(); stockOf = system; }
            this.nextUpdate = DateTime.UtcNow.AddMinutes(this.updateAfterMinutesElapsed);
            if (System.Threading.Interlocked.Exchange(ref refreshing, 1) != 0) return;
            System.Threading.ThreadPool.QueueUserWorkItem(_ =>
            {
                try
                {
                    string fetchedFor;
                    do { fetchedFor = Control.State?.CurrentSystem?.Name; FetchStock(); }
                    while (fetchedFor != Control.State?.CurrentSystem?.Name);   // the ship moved on meanwhile
                }
                catch (Exception e) { PersistentMapClient.Logger.LogError(e); }
                finally { refreshing = 0; }
            });
        }

        protected virtual void FetchStock()
        {
            PersistentMapClient.Logger.Log($"OnlineShop.RefreshShop called for system: {Control.State.CurrentSystem?.Name}");

            // Always try system shop first for all planets
            PersistentMapClient.Logger.Log($"OnlineShop: Checking system shop for {Control.State?.CurrentSystem?.Name}");
            inventory = Web.GetShopForSystem(Control.State?.CurrentSystem?.Name);
            
            if (inventory != null && inventory.Count > 0)
            {
                PersistentMapClient.Logger.Log($"OnlineShop: System shop returned {inventory.Count} items for {Control.State?.CurrentSystem?.Name}");
            }
            else if (!Web.FactionMarketAvailable(Control.State.Sim, RelatedFaction))
            {
                PersistentMapClient.Logger.Log($"OnlineShop: No system shop items and faction market not available for {RelatedFaction?.Name}");
                inventory = new List<ShopDefItem>();
            }
            else
            {
                PersistentMapClient.Logger.Log($"OnlineShop: No system shop items, using faction shop for {RelatedFaction?.Name} in system {Control.State.CurrentSystem?.Name}");
                inventory = Web.GetShopForFaction(RelatedFaction, isBlackMarket);
                
                if (inventory == null)
                {
                    PersistentMapClient.Logger.Log($"OnlineShop: Faction inventory was null, creating empty list");
                    inventory = new List<ShopDefItem>();
                }
            }
            
            this.nextUpdate = DateTime.UtcNow.AddMinutes(this.updateAfterMinutesElapsed);
            this.needsRefresh = false;
            PersistentMapClient.Logger.Log($"OnlineShop.RefreshShop completed with {inventory.Count} items");
        }

        public List<ShopDefItem> Items
        {
            get
            {
                // After a purchase the new stock is fetched at once; stock only due by time is fetched by a worker and
                // the current stock is shown meanwhile, so the store never waits on the server (finding C-P9).
                if (this.needsRefresh || DateTime.UtcNow.Ticks > this.nextUpdate.Ticks) this.RefreshShop();
                return this.inventory;
            }
        }

        /*public int GetPrice(TypedShopDefItem item)
        {
            return (int)(item.Description.Cost * item.DiscountModifier);
        }*/

        public float GetDiscount(TypedShopDefItem item)
        {
            if (item == null)
            {
                PersistentMapClient.Logger.LogIfDebug("Null discount item recvd");
                return 1.0f;
            }
            return item.DiscountModifier;
        }

        public virtual bool Purshase(ShopDefItem item, int quantity)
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
                // Check if this is a system shop (Terra factory) or faction shop
                bool isSystemShop = Control.State?.CurrentSystem?.Name == "Terra";
                bool purchaseSuccess = false;
                
                if (isSystemShop)
                {
                    PersistentMapClient.Logger.Log($"OnlineShop.Purshase: Using system shop purchase for {Control.State.CurrentSystem.Name}");
                    purchaseSuccess = Web.PostBuySystemItems(Fields.shopItemsSold, Control.State.CurrentSystem.Name);
                }
                else
                {
                    PersistentMapClient.Logger.Log($"OnlineShop.Purshase: Using faction shop purchase for {RelatedFaction?.Name}");
                    purchaseSuccess = Web.PostBuyItems(Fields.shopItemsSold, RelatedFaction, isBlackMarket);
                }
                
                if (purchaseSuccess)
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

        public bool OnSellItem(ShopDefItem item, int num)
        {
            if (Exists && Web.CanPostSoldItems())
            {
                Fields.currentShopOwner = RelatedFaction;
                if (!Fields.shopItemsPosted.ContainsKey(item.ID))
                {
                    ShopDefItem pItem = new ShopDefItem(item);
                    pItem.Count = num;
                    Fields.shopItemsPosted.Add(item.ID, pItem);
                }
                else
                {
                    Fields.shopItemsPosted[item.ID].Count += num;
                }
                return true;
            }
            return false;
        }
    }
}
