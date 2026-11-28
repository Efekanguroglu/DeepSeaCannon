namespace CannonDeepSea.Buildings
{
    /// <summary>İnci üreten yapı (çiftlik, kale, şamandıra). Üretim parıltısı ve "+4" yazısı bunu dinler.</summary>
    public interface IPearlProducer
    {
        /// <summary>Her üretimde, takıma geçen inci miktarı (yuvarlanmış).</summary>
        event System.Action<int> PearlsProduced;
    }

    /// <summary>Yükseltilebilen yapının seviyeye göre güçlenen kısmı (üretim, atış hızı, kalkan…).</summary>
    public interface IUpgradeHandler
    {
        void ApplyLevel(int level);
    }
}
