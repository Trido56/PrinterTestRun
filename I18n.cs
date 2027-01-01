using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;

namespace PrinterTestRun
{
    static class I18n
    {
        public static string Lang = "en";
        static Dictionary<string, Dictionary<string, string>> dict = new Dictionary<string, Dictionary<string, string>>
        {
            { "en", new Dictionary<string, string> {
                {"print", "Print test page"}, {"show", "Show test page"}, {"settings", "Settings"}, {"exit", "Exit"},
                {"due", "Time to print test!"}, {"next", "Next test in"}, {"reminder", "Reminder"},
                {"body", "It is recommended to print a test page to keep the print head from drying out. Prints on a single sheet using minimal ink."},
                {"manual", "Mark manual print"}, {"open", "Open image"}, {"printer", "Printer:"}, {"save", "Save"}, {"lang", "Language:"},
                {"day", "day"}, {"days", "days"}
            }},
            { "ru", new Dictionary<string, string> {
                {"print", "Печать тест-страницы"}, {"show", "Показать тест-страницу"}, {"settings", "Настройки"}, {"exit", "Выход"},
                {"due", "Пора печатать тест!"}, {"next", "Следующий тест через"}, {"reminder", "Напоминание"},
                {"body", "Рекомендуется напечатать тест-страницу, чтобы головка не засохла. Печать на одном листе минимально расходует краску."},
                {"manual", "Отметить, что печать выполнялась вручную"}, {"open", "Открыть картинку"}, {"printer", "Принтер:"}, {"save", "Сохранить"}, {"lang", "Язык:"},
                {"day", "день"}, {"days", "дней"}
            }},
            { "de", new Dictionary<string, string> {
                {"print", "Testseite drucken"}, {"show", "Testseite anzeigen"}, {"settings", "Einstellungen"}, {"exit", "Beenden"},
                {"due", "Zeit für einen Testdruck!"}, {"next", "Nächster Test in"}, {"reminder", "Erinnerung"},
                {"body", "Es wird empfohlen, eine Testseite zu drucken, damit der Druckkopf nicht austrocknet. Druckt auf einem Blatt mit minimalem Tintenverbrauch."},
                {"manual", "Manuellen Druck markieren"}, {"open", "Bild öffnen"}, {"printer", "Drucker:"}, {"save", "Speichern"}, {"lang", "Sprache:"},
                {"day", "Tag"}, {"days", "Tage"}
            }},
            { "es", new Dictionary<string, string> {
                {"print", "Imprimir página de prueba"}, {"show", "Mostrar página de prueba"}, {"settings", "Configuración"}, {"exit", "Salir"},
                {"due", "¡Hora de imprimir la prueba!"}, {"next", "Próxima prueba en"}, {"reminder", "Recordatorio"},
                {"body", "Se recomienda imprimir una página de prueba para evitar que el cabezal se seque. Se imprime en una sola hoja usando tinta mínima."},
                {"manual", "Marcar impresión manual"}, {"open", "Abrir imagen"}, {"printer", "Impresora:"}, {"save", "Guardar"}, {"lang", "Idioma:"},
                {"day", "día"}, {"days", "días"}
            }},
            { "fr", new Dictionary<string, string> {
                {"print", "Imprimer la page de test"}, {"show", "Afficher la page de test"}, {"settings", "Paramètres"}, {"exit", "Quitter"},
                {"due", "Il est temps d'imprimer un test !"}, {"next", "Prochain test dans"}, {"reminder", "Rappel"},
                {"body", "Il est recommandé d'imprimer une page de test pour éviter que la tête d'impression ne sèche. Utilise une seule feuille et peu d'encre."},
                {"manual", "Marquer comme imprimé manuellement"}, {"open", "Ouvrir l'image"}, {"printer", "Imprimante :"}, {"save", "Enregistrer"}, {"lang", "Langue :"},
                {"day", "jour"}, {"days", "jours"}
            }},
            { "zh", new Dictionary<string, string> {
                {"print", "打印测试页"}, {"show", "显示测试页"}, {"settings", "设置"}, {"exit", "退出"},
                {"due", "是时候打印测试了！"}, {"next", "下次测试在"}, {"reminder", "提醒"},
                {"body", "建议打印测试页以防止打印头干燥。使用单张纸，耗墨量极小。"},
                {"manual", "标记为手动打印"}, {"open", "打开图像"}, {"printer", "打印机："}, {"save", "保存"}, {"lang", "语言："},
                {"day", "天"}, {"days", "天"}
            }},
            { "uk", new Dictionary<string, string> {
                {"print", "Друк тестової сторінки"}, {"show", "Показати тестову сторінку"}, {"settings", "Налаштування"}, {"exit", "Вихід"},
                {"due", "Час друкувати тест!"}, {"next", "Наступний тест через"}, {"reminder", "Нагадування"},
                {"body", "Рекомендується надрукувати тестову сторінку, щоб головка не пересохла. Друк на одному аркуші з мінімальною витратою чорнила."},
                {"manual", "Відмітити ручний друк"}, {"open", "Відкрити зображення"}, {"printer", "Принтер:"}, {"save", "Зберегти"}, {"lang", "Мова:"},
                {"day", "день"}, {"days", "днів"}
            }}
        };

        public static string T(string key)
        {
            if (dict.ContainsKey(Lang) && dict[Lang].ContainsKey(key)) return dict[Lang][key];
            if (dict["en"].ContainsKey(key)) return dict["en"][key];
            return key;
        }

        public static string Days(int n)
        {
            if (Lang == "ru") {
                int a = n % 10, b = n % 100;
                if (a == 1 && b != 11) return n + " день";
                if (a >= 2 && a <= 4 && (b < 12 || b > 14)) return n + " дня";
                return n + " дней";
            }
            return n + " " + (n == 1 ? T("day") : T("days"));
        }
    }
}
