using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PersistentMapAPI.Domain
{
    public class PurchasedItem
    {
        public string ID;
        public int Count;
        public int Cost = 0;
        public string TransactionId = "";
        public int remainingFunds = 0;
    }
}
