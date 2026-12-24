namespace EldritchShop.Shop
{
    /// <summary>One curio the player owns. It does not tell what it is until it is identified.</summary>
    public sealed class CurioItem
    {
        public CurioItem(CurioData data) => Data = data;

        public CurioData Data { get; }
        public bool IsIdentified { get; private set; }
        public string DisplayName => IsIdentified ? Data.DisplayName : "Unidentified curio";

        public void Identify() => IsIdentified = true;
    }
}
