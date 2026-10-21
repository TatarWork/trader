namespace TraderBot.Domain.Enums
{
    /// <summary>
    /// Таймфреймы радара. Три ключевых соответствуют стратегии «три экрана»:
    /// Hour2 → экран 1 (тренд), Min30 → экран 2 (подготовка), Min5 → экран 3 (вход).
    /// Остальные — для гибкости (бэктест, эксперименты).
    /// </summary>
    public enum TimeFrame
    {
        Min1,

        Min5,

        Min15,

        Min30,

        Hour1,

        Hour2,

        Hour4,

        Day1
    }
}
