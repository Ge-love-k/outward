using System.IO;
using UnityEditor;
using UnityEngine;

public static class VisitorDataGenerator
{
    private const string FolderPath = "Assets/_Game/ScriptableObjects/Visitors";

    [MenuItem("Outbound/Generate 15 Visitors")]
    public static void GenerateAll()
    {
        if (!Directory.Exists(FolderPath))
            Directory.CreateDirectory(FolderPath);

        CreateVisitor("01_Morozov", "Морозов В. П.", "А 412 КВ", "04-101", "10.12.1998", "31.12.1998",
            "Лесопилка №2", "Пиломатериалы", false, "", "19:30",
            "Здорово, командир. Вот пропуск, везу доски на вторую лесопилку. Мороз крепчает, а?",
            "", true, "", false, false);

        CreateVisitor("02_Savelyeva", "Савельева Е. А.", "В 089 МР", "04-092", "01.11.1998", "20.12.1998",
            "Жилой сектор", "Продукты", false, "", "19:45",
            "Добрый вечер! Я в жилой посёлок, продукты в столовую везу. Пропустите поскорее, пожалуйста.",
            "Ой, неужели просрочен? Ну пожалуйста, там же люди ждут продукты... Ладно, придётся обратно в контору ехать.",
            false, "Пропуск просрочен (до 20.12.1998).", false, false);

        CreateVisitor("03_Kuznetsov", "Кузнецов П. С.", "К 311 ОТ", "04-115", "18.12.1998", "31.12.1998",
            "Склад ГСМ", "Пустая тара (бочки)", false, "", "20:05",
            "Привет, начальник. Бочки пустые везу на склад ГСМ под заправку. Документы вот.",
            "", true, "", false, false);

        CreateVisitor("04_Gromov", "Громов Д. В.", "М 774 ОЕ", "04-108", "15.12.1998", "28.12.1998",
            "Лесопилка №2", "Инструменты", false, "", "20:20",
            "Вечер добрый. Я Артём, от брата машину перегоняю с инструментами. Он заболел, сам не смог.",
            "Да ладно тебе, брат родной же! Ну какая разница-то... Эх, бюрократы.",
            false, "Чужой пропуск (в документе Громов Д. В., за рулём Артём).", false, false);

        CreateVisitor("05_Karpov", "Карпов Р. Н.", "С 502 ХК", "04-121", "22.12.1998", "29.12.1998",
            "Метеопост", "Спецоборудование", false, "", "20:40",
            "Здравствуйте. Оборудование везу на метеостанцию, там у них датчики барахлят из-за бурана.",
            "", true, "", false, false);

        CreateVisitor("06_Sokolov", "Соколов И. М.", "Т 981 ЕВ", "04-113", "14.12.1998", "26.12.1998",
            "Заброшенный карьер", "Металлолом", false, "", "21:00",
            "Мужик, здорово. На карьер еду, железяки сгрузить надо. Доки держи.",
            "В смысле нельзя? Да какой там запрет, кому этот карьер нужен вообще... Тьфу.",
            false, "Запрещённая цель и груз (металлолом).", false, false);

        CreateVisitor("07_Volkov", "Волков Д. А.", "Х 214 ОВ", "04-119", "20.12.1998", "30.12.1998",
            "Склад ГСМ", "Дизель (цистерна)", false, "", "21:15",
            "Браток, открой побыстрее, соляру везу на генераторы. Морозище давит, цистерна остывает. (Номер на авто: Х 241 ОВ)",
            "Чего? Цифры перепутали в конторе? Да быть не может... Из-за одной цифры стоять теперь?",
            false, "Не совпадает номер (в пропуске Х 214 ОВ, на авто Х 241 ОВ).", false, false);

        CreateVisitor("08_Orlova", "Орлова А. И.", "М 615 АЕ", "04-124", "24.12.1998", "25.12.1998",
            "Жилой сектор", "Медикаменты", true, "Срочная доставка", "21:35",
            "Здравствуйте! Доставка медикаментов в жилой сектор, срочный рейс. Вот спецпропуск.",
            "", true, "", false, false);

        CreateVisitor("09_PhoneCall_01", "", "", "", "", "", "", "", false, "", "21:50",
            "Дежурный? Это штаб. После 22:00 въезд СТРОГО со спецдопуском \"Ночная смена\". И ещё: серый универсал О 551 РР не пускать ни под каким предлогом. Понял?",
            "", false, "", true, false);

        CreateVisitor("10_Stepanov", "Степанов Ю. Б.", "Н 803 КМ", "04-127", "23.12.1998", "28.12.1998",
            "Лесопилка №2", "Смена караула", true, "Ночная смена", "22:05",
            "Здорово, полуночник. Заступаю на ночную смену на лесопилку. Спецдопуск при мне.",
            "", true, "", false, false);

        CreateVisitor("11_Mikhailov", "Михайлов С. К.", "О 551 РР", "04-110", "16.12.1998", "27.12.1998",
            "Лесопилка №2", "Запчасти", true, "Ночная смена", "22:25",
            "Командир, открой шлагбаум. Ночная смена, запчасти на лесопилку везу. Вот бумага, всё нормально.",
            "По звонку, значит?.. Быстро же они. Ладно, уезжаю.",
            false, "Номер О 551 РР запрещён по звонку из штаба.", false, false);

        CreateVisitor("12_Belov", "Белов Н. Г.", "Х 301 НА", "04-117", "20.12.1998", "30.12.1998",
            "Метеопост", "Провизия", false, "", "22:40",
            "Извини, паря, задержался у леса — занесло колею. На метеопост еду, продукты везу. Пропустишь?",
            "Эй, ну какой спецдопуск ночью? Продукты же пропадут... Ну ты даёшь.",
            false, "После 22:00 отсутствует спецдопуск.", false, false);

        CreateVisitor("13_Kovalev", "Ковалёв С. А.", "А 412 КВ", "04-131", "26.12.1998", "31.12.1998",
            "Склад ГСМ", "—", true, "Ночная смена", "23:10",
            "Я проезжал тут сегодня... Ты разве не помнишь меня? Впусти. На улице кто-то ходит вдоль леса.",
            "Зря... Там, сзади... холодно.",
            false, "Дата выдачи из будущего (26.12.1998) и дубликат номера А 412 КВ.", false, false);

        CreateVisitor("14_PhoneCall_02", "", "", "", "", "", "", "", false, "", "23:45",
            "Дежурный?! Ты там кого пропускаешь?! Со стороны старой трассы машина поехала к тебе, без номеров, фар нет! Запри дверь в будку и не...",
            "", false, "", true, false);

        CreateVisitor("15_Unknown", "[НЕЧИТАЕМО]", "— — — —", "04-000", "24.12.1998", "НАВСЕГДА",
            "Будка №4", "ТЫ", true, "—", "23:59",
            "Смена окончена, дежурный. Выходи из будки. Мы тебя ждём.",
            "", false, "", false, true);

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("Создано 15 событий в " + FolderPath);
    }

    private static void CreateVisitor(
        string assetName,
        string driverName,
        string plateNumber,
        string passNumber,
        string passIssueDate,
        string passExpiryDate,
        string destination,
        string cargoInfo,
        bool hasSpecialPermit,
        string specialPermitLabel,
        string arrivalTime,
        string dialogueLine,
        string denyReaction,
        bool shouldAllow,
        string violationReason,
        bool isPhoneCall,
        bool isFinalVisitor)
    {
        string path = $"{FolderPath}/{assetName}.asset";
        VisitorData data = AssetDatabase.LoadAssetAtPath<VisitorData>(path);
        if (data == null)
        {
            data = ScriptableObject.CreateInstance<VisitorData>();
            AssetDatabase.CreateAsset(data, path);
        }

        data.driverName = driverName;
        data.plateNumber = plateNumber;
        data.passNumber = passNumber;
        data.passIssueDate = passIssueDate;
        data.passExpiryDate = passExpiryDate;
        data.destination = destination;
        data.cargoInfo = cargoInfo;
        data.hasSpecialPermit = hasSpecialPermit;
        data.specialPermitLabel = specialPermitLabel;
        data.arrivalTime = arrivalTime;
        data.dialogueLine = dialogueLine;
        data.denyReaction = denyReaction;
        data.shouldAllow = shouldAllow;
        data.violationReason = violationReason;
        data.isPhoneCall = isPhoneCall;
        data.isFinalVisitor = isFinalVisitor;

        EditorUtility.SetDirty(data);
    }
}