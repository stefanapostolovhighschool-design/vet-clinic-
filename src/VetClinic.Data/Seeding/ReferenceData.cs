using VetClinic.Data.Entities;

namespace VetClinic.Data.Seeding;

/// <summary>
/// Reference data inserted by migrations (HasData). Ids are fixed so migrations stay stable.
/// </summary>
public static class ReferenceData
{
    public static readonly Species[] Species =
    [
        new() { Id = 1, Name = "Куче" },
        new() { Id = 2, Name = "Котка" },
        new() { Id = 3, Name = "Птица" },
        new() { Id = 4, Name = "Гризач" },
        new() { Id = 5, Name = "Влечуго" },
        new() { Id = 6, Name = "Друго" },
    ];

    public static readonly Vaccine[] Vaccines =
    [
        new() { Id = 1, Name = "Бяс", ValidityMonths = 12 },
        new() { Id = 2, Name = "DHPPi", ValidityMonths = 12 },
        new() { Id = 3, Name = "Лептоспироза", ValidityMonths = 12 },
        new() { Id = 4, Name = "Котешка тройна ваксина", ValidityMonths = 12 },
        new() { Id = 5, Name = "Кучешка кашлица", ValidityMonths = 12 },
    ];

    public static readonly Medication[] Medications =
    [
        new() { Id = 1, Name = "Амоксицилин", Description = "Антибиотик с широк спектър на действие." },
        new() { Id = 2, Name = "Мелоксикам", Description = "Нестероидно противовъзпалително и обезболяващо средство." },
        new() { Id = 3, Name = "Празиквантел", Description = "Средство срещу вътрешни паразити (тении)." },
        new() { Id = 4, Name = "Фипронил", Description = "Средство срещу бълхи и кърлежи." },
        new() { Id = 5, Name = "Метронидазол", Description = "Антибактериално и антипротозойно средство." },
    ];
}
