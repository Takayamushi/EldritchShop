using System;
using System.Linq;

namespace EldritchShop.Shop
{
    /// <summary>Finds out what a curio is, for a flat fee.</summary>
    public sealed class Identification
    {
        private readonly Inventory storage;
        private readonly Wallet wallet;

        public Identification(Inventory storage, Wallet wallet, int fee)
        {
            this.storage = storage;
            this.wallet = wallet;
            Fee = fee;
        }

        public int Fee { get; }

        /// <summary>
        /// True while the player can neither pay nor sell anything, so that they never get stuck.
        /// The curio that is identified for free can be sold, which ends it.
        /// </summary>
        public bool IsFree => !wallet.CanPay(Fee) && !storage.Curios.Any(curio => curio.IsIdentified);

        public bool CanIdentify(CurioItem curio) => !curio.IsIdentified && (IsFree || wallet.CanPay(Fee));

        public void Identify(CurioItem curio)
        {
            if (!CanIdentify(curio))
                throw new InvalidOperationException($"{curio.DisplayName} cannot be identified now.");
            if (!IsFree)
                wallet.Pay(Fee);
            curio.Identify();
        }
    }
}
