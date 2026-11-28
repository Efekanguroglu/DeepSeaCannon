namespace CannonDeepSea.Core
{
    /// <summary>
    /// Fareyi bir arayüz tuttuğunda (ör. inşa çarkı) oyun içi fare kullanımı durur: nişan, ateş ve inşa önizlemesi.
    /// </summary>
    public static class UiFocus
    {
        public static bool Captured { get; set; }
    }
}
