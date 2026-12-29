// Standalone smoke test for the Release client. No Unity startup, saves or network calls.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Threading;
using Localize;
using PersistentMapAPI;
using PersistentMapAPI.Domain;
using PersistentMapClient;
using Culture = Localize.Strings.Culture;

internal static class WarTextTests
{
    // Do not call LoadCulture here: the Unity resource loader is not running.
    private sealed class Provider : BattleTech.CSVStringsProvider
    {
        public void Select(Culture value) { culture = value; }
    }

    private static void Equal(string expected, string actual)
    {
        if (expected != actual)
            throw new Exception("Expected [" + expected + "], got [" + actual + "]");
    }

    public static void Main()
    {
        Thread.CurrentThread.CurrentCulture = CultureInfo.InvariantCulture;
        var loss = new MissionReceipt { Registered = true, Control = null, Notes = null };
        const string englishLoss = "A defeat moves nothing on the map.";
        Equal(englishLoss, Helper.DescribeReceipt(loss));

        var provider = new Provider();
        provider.Select(Culture.CULTURE_EN_US);
        Strings.Initialize(provider, null);

        var win = new MissionReceipt
        {
            System = "War Reward", Employer = "Davion", Target = "Liao",
            Flipped = true, OldOwner = "Liao", NewOwner = "Davion",
            FortificationLost = 7, PointsTraded = 12, EmployerBefore = 41, EmployerAfter = 53,
            TargetBefore = 59, TargetAfter = 47, Currency = 12500, Duplicate = true,
            Notes = new List<string> { "", "Event {0}" }, RegistrationNote = "Use /register ABC123",
            RankNews = new List<string> { "Commander: Factory" },
            Control = new List<FactionControl> { new FactionControl(Faction.Davion, 53) }
        };
        const string original = "Event {0}\n\nPLANET CAPTURED: War Reward passes from Liao to Davion."
            + "\n\nYou tore down 7 points of Liao fortification."
            + "\n\nDavion control: 41 -> 53 (+12).  Liao: 59 -> 47."
            + "\n\nControl now: Davion 53."
            + "\n\nWar account: +12,500. This is your GNWars balance in Discord (/balance), not your company funds."
            + "\n\nUse /register ABC123\n\n(The server already had this result; it was not counted twice.)"
            + "\n\nCommander: Factory";
        foreach (Culture culture in Enum.GetValues(typeof(Culture)))
        {
            provider.Select(culture);
            if (culture == Culture.CULTURE_RU_RU) continue;
            Equal(englishLoss, Helper.DescribeReceipt(loss));
            Equal(original, Helper.DescribeReceipt(win));
        }

        provider.Select(Culture.CULTURE_RU_RU);
        Equal("При поражении обстановка на карте не меняется.", Helper.DescribeReceipt(loss));
        Equal("Event {0}\n\nПЛАНЕТА ЗАХВАЧЕНА: War Reward. Смена контроля: Liao -> Davion."
            + "\n\nУрон укреплениям фракции Liao: 7 ед."
            + "\n\nКонтроль фракции Davion: 41 -> 53 (+12).  Liao: 59 -> 47."
            + "\n\nТекущий контроль: Davion 53."
            + "\n\nНа военный счёт зачислено +" + 12500.ToString("N0", CultureInfo.GetCultureInfo("ru-RU")) + ". Это ваш баланс GN Wars в Discord (/balance). Средства роты учитываются отдельно."
            + "\n\nUse /register ABC123\n\n(Сервер уже получил этот результат и не засчитал его повторно.)"
            + "\n\nCommander: Factory", Helper.DescribeReceipt(win));

        var contract = new MissionReceipt { WarMission = false, NonWarReason = "Server reason", Registered = true };
        Equal("Это обычный контракт. Обстановка на карте войны не изменилась.\n\nServer reason",
            Helper.DescribeReceipt(contract));
        contract.Currency = 750;
        Equal("Это обычный контракт. Обстановка на карте войны не изменилась.\n\nServer reason"
            + "\n\nНа военный счёт зачислено +750 по сниженной ставке за обычный контракт."
            + " Это ваш баланс GN Wars в Discord (/balance). Средства роты учитываются отдельно.",
            Helper.DescribeReceipt(contract));
        contract.Currency = 0;
        contract.Verified = false;
        Equal("Файлы игры отличаются от сборки, поэтому задание не повлияло на карту войны."
            + "\n\nServer reason\n\nВ лаунчере GN Wars нажмите «Repair install», чтобы восстановить исходные файлы. Запускайте игру через лаунчер.",
            Helper.DescribeReceipt(contract));

        provider.Select(Culture.CULTURE_EN_US);
        Equal(original, Helper.DescribeReceipt(win));
        Console.WriteLine("Passed receipt, culture switch and fallback checks.");
    }
}
