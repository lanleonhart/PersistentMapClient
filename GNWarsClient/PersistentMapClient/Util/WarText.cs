using System.Globalization;
using Localize;
using PersistentMapAPI.Domain;

namespace PersistentMapClient
{
    // Resolve the language at display time. Mod initialization can precede the game's
    // strings provider. Keep English as the fallback and never translate arbitrary input.
    internal static class WarText
    {
        private static bool Russian => Strings.Initialized && Strings.CurrentCulture == Strings.Culture.CULTURE_RU_RU;
        private static string Pick(string english, string russian) => Russian ? russian : english;

        internal static string SaveEdited => Pick("Save Edited!", "Сохранение изменено!");
        internal static string SaveEditedMessage => Pick(
            "You have edited your save file in a way that disqualifies you from the war game, your missions wont be influenceing the war. All other fucntions work as normally.",
            "Из-за изменений в сохранении вы не можете участвовать в войне. Ваши задания не повлияют на карту войны. Остальные функции доступны.");
        internal static string SaveInvalid => Pick("Save Invalid", "Карьера недоступна на карте войны");
        internal static string SaveInvalidMessage => Pick(
            "This Career has been used in Offline(WIIC or GaW) mode and is not able to participate in the Online map",
            "Эту карьеру уже запускали в автономном режиме (WIIC или GaW). Она не может участвовать в войне на общей карте.");
        internal static string MissionsWillNotCount => Pick("Missions will not count", "Задания не будут засчитываться");

        // Match only the client's own diagnostics, leaving the original reason intact for logs.
        internal static string SessionWarning(string reason)
        {
            if (Russian)
            {
                switch (reason)
                {
                    case "This game was not started through the GN Wars launcher, so its files were never checked.":
                        reason = "Игра запущена без лаунчера GN Wars. Файлы не проверены.";
                        break;
                    case "The launcher found files on this install that do not match the mod pack.":
                        reason = "Лаунчер обнаружил файлы, которые отличаются от файлов сборки.";
                        break;
                    case "This session has no record of when the install was last checked.":
                        reason = "Для этого сеанса нет данных о времени последней проверки файлов.";
                        break;
                    case "The install was checked well before this game started, which usually means the game was restarted without the launcher.":
                        reason = "С момента проверки файлов прошло слишком много времени. Возможно, игру перезапустили без лаунчера.";
                        break;
                }
            }
            return reason + "\n\n" + Pick(
                "You can play normally, but nothing you fly this session will move planetary control. Close the game and press Play in the GN Wars launcher to fix it.",
                "Играть можно, но задания этого сеанса не повлияют на контроль над планетами. Закройте игру и нажмите Play в лаунчере GN Wars.");
        }

        internal static string ConnectionFailure => Pick("Connection Failure", "Ошибка подключения");
        internal static string MapUnavailable => Pick("Map could not be downloaded", "Не удалось загрузить карту войны.");
        internal static string WarActivities => Pick("War Activities", "Боевые действия");
        internal static string OwnerChanged(string newOwner, string system, string oldOwner) => Russian
            ? $"Система {system} захвачена. Смена контроля: {oldOwner} -> {newOwner}."
            : $"{newOwner} forces captured {system} from {oldOwner}";
        internal static string PriorityNews => Pick("Priority HPG News", "Срочная сводка по сети ГПГ");
        internal static string PackageDelivery => Pick("Package Delivery", "Доставка посылки");
        internal static string PackageMessage => Pick(
            "Commander,\n\nSomeone dropped a package off for you, advance a day to open it",
            "Командир,\n\nвам оставили посылку. Перейдите к следующему дню, чтобы её открыть.");
        internal static string InnNews => Pick("INN News", "Новости INN");
        internal static string TimedNews(string text, int hours) => Russian
            ? $"{text}\n\nОсталось часов: {hours}" : $"{text}\n\nHours Remaining:{hours}";
        internal static string WarReward => Pick("War Reward", "Награда за участие в войне");

        internal static string ContractViolation => Pick("CONTRACT VIOLATION", "НАРУШЕНИЕ КОНТРАКТА");
        internal static string ContractWarning => Russian
            ? "Командир, мы уже связаны контрактом. Пока не выполним его, новый взять не сможем. Нам и так хватает тех, кто в нас стреляет. Давайте обойдёмся без юристов."
            : Strings.T("Commander, we're locked into our existing contract already. We can't take another one without seeing this one through first. We've got enough problems with people shooting us already, let's not add lawyers to the mix.");
        internal static string InvalidMission => Pick("Invalid Mission!", "Задание не засчитано!");
        internal static string InvalidMissionMessage => Pick("Something went wrong with your mission, result not uploaded.",
            "При выполнении задания произошла ошибка. Результат не отправлен.");
        internal static string Surrounded => Pick("You are surrounded!", "Вы в окружении!");
        internal static string SurroundedMessage => Pick(
            "There is no more neighbor system in your factions control, so you didnt earn any influence here.",
            "Ваша фракция больше не контролирует ни одной соседней системы, поэтому здесь вы не получили влияния.");
        internal static string AllianceEnded(string faction) => Russian
            ? $"Фракция {faction} больше не ваш союзник. Результат задания не отправлен на карту войны. Вы получили обычную оплату по контракту."
            : $"{faction} is no longer your ally, so this mission was not sent to the war. You were paid as for any contract.";

        internal static string ResultSaved => Pick("Result Saved", "Результат сохранён");
        internal static string ResultRefused => Pick("Result Refused", "Результат отклонён");
        internal static string ServerUnreachable(int count) => Russian
            ? $"Нет связи с сервером войны. Результат сохранён и будет отправлен автоматически. В очереди: {count}."
            : $"The war server could not be reached. Your result is saved and will be sent automatically ({count} waiting).";
        internal static string RetryReason => Pick("The war server could not take your result right now.",
            "Сервер войны пока не смог принять результат.");
        internal static string ResultQueued(string reason, int count) => Russian
            ? $"{reason} Результат сохранён и будет отправлен автоматически. В очереди: {count}."
            : $"{reason} It is saved and will be sent automatically ({count} waiting).";
        internal static string RefusedReason => Pick("The war server refused this result.", "Сервер войны отклонил результат.");
        internal static string SaveFailed => Pick("Something went wrong saving your result. See persistent_map_client.log.",
            "Не удалось сохранить результат. Подробности в файле persistent_map_client.log.");

        internal static string WarReport => Pick("War Report: ", "Военная сводка: ");
        internal static string ContractReport => Pick("Contract Report: ", "Отчёт по контракту: ");
        internal static string Unregistered => Pick(
            "This career is not registered, so its influence is capped. Register it in Discord to count in full.",
            "Эта карьера не зарегистрирована, поэтому её влияние ограничено. Зарегистрируйте карьеру в Discord, чтобы влияние засчитывалось полностью.");
        internal static string Registration(string id, bool copied)
        {
            if (Russian)
                return $"Эта карьера не зарегистрирована, поэтому её влияние ограничено. ID карьеры: {id}."
                    + (copied ? " ID скопирован в буфер обмена. Вставьте его в команду /register в Discord."
                              : " Укажите этот ID в команде /register в Discord.");
            return "This career is not registered, so its influence is capped. Its Career ID is " + id
                + (copied ? " and has been copied to your clipboard: paste it into /register in Discord." : ". Give it to /register in Discord.");
        }

        internal static string InstallMismatch => Pick("This install does not match the mod pack, so the mission did not move the war map.",
            "Файлы игры отличаются от сборки, поэтому задание не повлияло на карту войны.");
        internal static string RepairInstall => Pick("Start the game through the GNWars launcher and use Repair install to put the original files back.",
            "В лаунчере GN Wars нажмите «Repair install», чтобы восстановить исходные файлы. Запускайте игру через лаунчер.");
        internal static string ContractOnly => Pick("Contract work, not a war mission: the map did not move.",
            "Это обычный контракт. Обстановка на карте войны не изменилась.");
        internal static string Duplicate => Pick("(The server already had this result; it was not counted twice.)",
            "(Сервер уже получил этот результат и не засчитал его повторно.)");
        internal static string Captured(MissionReceipt r) => Russian
            ? $"ПЛАНЕТА ЗАХВАЧЕНА: {r.System}. Смена контроля: {r.OldOwner} -> {r.NewOwner}."
            : $"PLANET CAPTURED: {r.System} passes from {r.OldOwner} to {r.NewOwner}.";
        internal static string Fortification(MissionReceipt r) => Russian
            ? $"Урон укреплениям фракции {r.Target}: {r.FortificationLost} ед."
            : $"You tore down {r.FortificationLost} points of {r.Target} fortification.";
        internal static string ControlChange(MissionReceipt r) => Russian
            ? $"Контроль фракции {r.Employer}: {r.EmployerBefore} -> {r.EmployerAfter} (+{r.PointsTraded}).  {r.Target}: {r.TargetBefore} -> {r.TargetAfter}."
            : $"{r.Employer} control: {r.EmployerBefore} -> {r.EmployerAfter} (+{r.PointsTraded}).  {r.Target}: {r.TargetBefore} -> {r.TargetAfter}.";
        internal static string NoChange => Pick("The front did not move this time.", "На этот раз линия фронта не сдвинулась.");
        internal static string Defeat => Pick("A defeat moves nothing on the map.", "При поражении обстановка на карте не меняется.");
        internal static string ControlNow => Pick("Control now: ", "Текущий контроль: ");
        // BATTLETECH's language can differ from the operating system's regional settings.
        private static string RussianAmount(int amount) => amount.ToString("N0", CultureInfo.GetCultureInfo("ru-RU"));
        internal static string Credit(int amount) => Russian
            ? $"На военный счёт зачислено +{RussianAmount(amount)}." : $"War account: +{amount:N0}.";
        internal static string ReducedCredit(int amount) => Russian
            ? $"На военный счёт зачислено +{RussianAmount(amount)} по сниженной ставке за обычный контракт."
            : $"War account: +{amount:N0}, at the reduced rate for work outside the war.";
        internal static string BalanceNote => Pick(" This is your GNWars balance in Discord (/balance), not your company funds.",
            " Это ваш баланс GN Wars в Discord (/balance). Средства роты учитываются отдельно.");

        // Shop names are identifiers. Only the captions use these strings.
        internal static string Factory => Pick("FACTORY", "ЗАВОД");
        internal static string Online => Pick("Online", "Сетевой магазин");
        internal static string FactionShop(string faction) => Russian ? $"Онлайн · {faction}" : faction + " Online";
        internal static string BlackMarket(string faction) => Russian ? $"Чёрный рынок · {faction}" : faction + " Blackmarket";
    }
}
