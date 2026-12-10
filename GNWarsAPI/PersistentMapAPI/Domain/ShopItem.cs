using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PersistentMapAPI.Domain
{
    public class ShopItem
    {
        public int Count;
        public string UiName;

        public string ID { get; set; }

        public ShopItemType Type { get; set; }
    }
}
