namespace ShiftManagement.Application.Services;

/// <summary>
/// Genera los festivos de Colombia para un año dado.
/// Incluye festivos fijos y móviles (basados en Pascua).
/// </summary>
public static class ColombianHolidaysProvider
{
    public static IReadOnlyList<(DateTime Date, string Description)> GetHolidaysForYear(int year)
    {
        var list = new List<(DateTime, string)>();

        // Festivos fijos
        list.Add((new DateTime(year, 1, 1), "Año Nuevo"));
        list.Add((new DateTime(year, 1, 6), "Día de los Reyes Magos"));
        list.Add((new DateTime(year, 5, 1), "Día del Trabajo"));
        list.Add((new DateTime(year, 7, 20), "Día de la Independencia"));
        list.Add((new DateTime(year, 8, 7), "Batalla de Boyacá"));
        list.Add((new DateTime(year, 12, 8), "Inmaculada Concepción"));
        list.Add((new DateTime(year, 12, 25), "Navidad"));

        // Festivos móviles (basados en Pascua)
        var easter = GetEasterSunday(year);
        list.Add((easter.AddDays(-3), "Jueves Santo"));
        list.Add((easter.AddDays(-2), "Viernes Santo"));
        list.Add((easter.AddDays(39), "Ascensión del Señor"));
        list.Add((easter.AddDays(60), "Corpus Christi"));
        list.Add((easter.AddDays(68), "Sagrado Corazón"));

        // San José: 19 marzo, o lunes siguiente si no cae lunes
        var sanJose = new DateTime(year, 3, 19);
        list.Add((GetNextMondayIfNotMonday(sanJose), "Día de San José"));

        // San Pedro y San Pablo: 29 junio, o lunes siguiente
        var sanPedro = new DateTime(year, 6, 29);
        list.Add((GetNextMondayIfNotMonday(sanPedro), "San Pedro y San Pablo"));

        // Asunción: 15 agosto, o lunes siguiente
        var asuncion = new DateTime(year, 8, 15);
        list.Add((GetNextMondayIfNotMonday(asuncion), "Asunción de la Virgen"));

        // Día de la Raza: 12 octubre, o lunes siguiente
        var raza = new DateTime(year, 10, 12);
        list.Add((GetNextMondayIfNotMonday(raza), "Día de la Raza"));

        // Todos los Santos: 1 noviembre, o lunes siguiente
        var santos = new DateTime(year, 11, 1);
        list.Add((GetNextMondayIfNotMonday(santos), "Todos los Santos"));

        // Independencia de Cartagena: 11 noviembre, o lunes siguiente
        var cartagena = new DateTime(year, 11, 11);
        list.Add((GetNextMondayIfNotMonday(cartagena), "Independencia de Cartagena"));

        return list.OrderBy(x => x.Item1).ToList();
    }

    private static DateTime GetEasterSunday(int year)
    {
        // Algoritmo de Meeus para calcular Pascua
        var a = year % 19;
        var b = year / 100;
        var c = year % 100;
        var d = b / 4;
        var e = b % 4;
        var f = (b + 8) / 25;
        var g = (b - f + 1) / 3;
        var h = (19 * a + b - d - g + 15) % 30;
        var i = c / 4;
        var k = c % 4;
        var l = (32 + 2 * e + 2 * i - h - k) % 7;
        var m = (a + 11 * h + 22 * l) / 451;
        var month = (h + l - 7 * m + 114) / 31;
        var day = ((h + l - 7 * m + 114) % 31) + 1;
        return new DateTime(year, month, day);
    }

    private static DateTime GetNextMondayIfNotMonday(DateTime date)
    {
        return date.DayOfWeek == DayOfWeek.Monday ? date : date.AddDays((8 - (int)date.DayOfWeek) % 7);
    }
}
