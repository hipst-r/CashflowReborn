using System;
using System.Collections.Generic;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows;
using System.Windows.Media;

namespace CashflowReborn3D
{
    [ComVisible(true)]
    public sealed class MenuBridge
    {
        private readonly MainWindow owner;

        public MenuBridge(MainWindow owner)
        {
            this.owner = owner;
        }

        public void Close() { owner.ClosePanels(); }
        public void Buy(int type) { owner.MenuBuy(type); }
        public void Buy10(int type) { owner.MenuBuyMany(type, 10); }
        public void BuyMax(int type) { owner.MenuBuyMax(type); }
        public void BuyMany(int type, int count) { owner.MenuBuyMany(type, count); }
        public void Install(int type) { owner.MenuInstall(type); }
        public void LevelUpgrade(int kind) { owner.MenuLevelUpgrade(kind); }
        public void PrestigeUpgrade(int kind) { owner.MenuPrestigeUpgrade(kind); }
        public void DoPrestige() { owner.MenuDoPrestige(); }
        public void Save() { owner.MenuSave(); }
        public void Folder() { owner.MenuFolder(); }
        public void NewGame() { owner.MenuNewGame(); }
        public void TestReset() { owner.MenuTestReset(); }
        public void Language() { owner.MenuLanguage(); }
        public void OpenTab(int tab) { owner.MenuOpenTab(tab); }
        public void ToggleSound() { owner.MenuToggleSound(); }
        public void ResetCamera() { owner.MenuResetCamera(); }
        public void AdminMoney(int kind) { owner.MenuAdminMoney(kind); }
        public void AdminMult(int kind) { owner.MenuAdminMult(kind); }
        public void AdminPoints(int kind) { owner.MenuAdminPoints(kind); }
        public void AdminStock(int kind) { owner.MenuAdminStock(kind); }
        public void AdminClearNotes() { owner.MenuAdminClearNotes(); }
    }

    public partial class MainWindow
    {
        internal void MenuBuy(int type) { MenuBuyMany(type, 1); }

        internal void MenuBuyMany(int type, int count)
        {
            if (model == null) return;
            if (count < 1) count = 1;
            selectedType = type;
            if (model.Buy(type, count))
            {
                AudioFx.Play("buy");
                ShowToast("+" + count + " " + GenTypes.Items[type].DisplayName, GenTypes.Items[type].Color);
            }
            else
            {
                AudioFx.Play("error");
            }
            RefreshAll();
        }

        internal void MenuBuyMax(int type)
        {
            if (model == null) return;
            int max = model.MaxBuy(type);
            if (max <= 0)
            {
                AudioFx.Play("error");
                ShowToast(Loc.T("Не хватает денег", "Not enough money"), Color.FromRgb(255, 150, 130));
                RefreshAll();
                return;
            }
            MenuBuyMany(type, max);
        }

        internal void MenuInstall(int type) { BeginPlacement(type); }

        internal void MenuLevelUpgrade(int kind)
        {
            if (model == null) return;
            if (model.BuyLevelUpgrade(kind))
            {
                AudioFx.Play("level");
                ShowToast(kind == 0
                    ? Loc.T("Нотки/сек +1", "Notes/sec +1")
                    : Loc.T("Опыт +50%", "XP +50%"), Color.FromRgb(150, 255, 190));
            }
            else AudioFx.Play("error");
            RefreshAll();
        }

        internal void MenuPrestigeUpgrade(int kind)
        {
            if (model == null) return;
            if (model.BuyPrestigeUpgrade(kind))
            {
                AudioFx.Play("level");
                ShowToast(kind == 0
                    ? Loc.T("Нотки/сек +2", "Notes/sec +2")
                    : Loc.T("Шанс бонуса +0.5%", "Boost chance +0.5%"), Color.FromRgb(255, 205, 120));
            }
            else AudioFx.Play("error");
            RefreshAll();
        }

        internal void MenuDoPrestige()
        {
            DoPrestige();
            RefreshAll();
        }

        internal void MenuSave()
        {
            SaveGame(true);
            RefreshAll();
        }

        internal void MenuFolder() { OpenFolder(); }
        internal void MenuNewGame() { NewGame(); }

        internal void MenuTestReset()
        {
            if (model == null) return;
            if (MessageBox.Show(this,
                    Loc.T("Точно сбросить весь прогресс?\n\nЭто тестовая кнопка.", "Reset all progress?\n\nThis is a test button."),
                    Loc.T("Тестовый сброс", "Test reset"), MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes)
                return;
            model.TestReset();
            SaveGame(false);
            RefreshAll();
            AudioFx.Play("level");
            ShowToast(Loc.T("Прогресс сброшен.", "Progress reset."), Color.FromRgb(255, 190, 150));
        }

        internal void MenuLanguage() { LanguageChanged(); }

        internal void MenuOpenTab(int tab)
        {
            MenuKind kind = MenuKind.Inventory;
            if (tab == 2) kind = MenuKind.Shop;
            else if (tab == 3) kind = MenuKind.Prestige;
            else if (tab == 4) kind = MenuKind.Upgrades;
            else if (tab == 5) kind = MenuKind.Settings;
            else if (tab == 6) kind = MenuKind.Admin;
            if (currentPanel == kind) return;
            SetPanel(kind);
        }

        internal void MenuToggleSound()
        {
            soundEnabled = !soundEnabled;
            AudioFx.Enabled = soundEnabled;
            if (model != null) model.Sound = soundEnabled;
            AudioFx.Play("toggle");
            SaveGame(false);
            RefreshAll();
            ShowToast(soundEnabled
                ? Loc.T("Звук включён", "Sound on")
                : Loc.T("Звук выключен", "Sound off"),
                Color.FromRgb(190, 235, 255));
        }

        internal void MenuResetCamera()
        {
            if (scene == null) return;
            scene.ResetCamera();
            AudioFx.Play("click");
            ShowToast(Loc.T("Камера сброшена", "Camera reset"), Color.FromRgb(190, 235, 255));
            SaveGame(false);
            RefreshAll();
        }

        internal void MenuAdminMoney(int kind)
        {
            if (model == null) return;
            double amount = kind == 0 ? 1000 : kind == 1 ? 1000000 : 1000000000;
            model.Money += amount;
            model.Lifetime += amount;
            model.RunMoney += amount;
            AudioFx.Play("level");
            RefreshAll();
            SaveGame(false);
            ShowToast(Loc.T("Админ: выдано ", "Admin: granted ") + GameModel.N(amount), Color.FromRgb(150, 255, 190));
        }

        internal void MenuAdminMult(int kind)
        {
            if (model == null) return;
            if (kind == 3) model.Mult = 1.0;
            else model.Mult += kind == 0 ? 0.1 : kind == 1 ? 1.0 : 10.0;
            AudioFx.Play("level");
            RefreshAll();
            SaveGame(false);
            ShowToast(Loc.T("Админ: множитель x", "Admin: multiplier x") + GameModel.FmtMult(model.Mult), Color.FromRgb(255, 210, 120));
        }

        internal void MenuAdminPoints(int kind)
        {
            if (model == null) return;
            if (kind == 0) model.LevelPoints += 1;
            else if (kind == 1) model.Prestige += 1;
            else if (kind == 2) model.Level += 1;
            else model.Xp += 1000;
            AudioFx.Play("level");
            RefreshAll();
            SaveGame(false);
            ShowToast(Loc.T("Админ: очки выданы", "Admin: points granted"), Color.FromRgb(190, 235, 255));
        }

        internal void MenuAdminStock(int kind)
        {
            if (model == null) return;
            int count = kind == 0 ? 1 : kind == 1 ? 10 : 100;
            for (int i = 0; i < GenTypes.Items.Length; i++)
            {
                int v;
                model.Inventory.TryGetValue(i, out v);
                model.Inventory[i] = v + count;
            }
            model.Revision++;
            AudioFx.Play("level");
            RefreshAll();
            SaveGame(false);
            ShowToast(Loc.T("Админ: генераторы x", "Admin: generators x") + count, Color.FromRgb(150, 255, 190));
        }

        internal void MenuAdminClearNotes()
        {
            if (model == null) return;
            foreach (Gen3D g in model.Gens.Values) g.Notes = 0;
            model.Revision++;
            AudioFx.Play("click");
            RefreshAll();
            SaveGame(false);
            ShowToast(Loc.T("Админ: нотки очищены", "Admin: notes cleared"), Color.FromRgb(190, 235, 255));
        }

        private static string Esc(string s)
        {
            if (s == null) return "";
            StringBuilder b = new StringBuilder(s.Length + 16);
            foreach (char c in s)
            {
                if (c == '&') b.Append("&amp;");
                else if (c == '<') b.Append("&lt;");
                else if (c == '>') b.Append("&gt;");
                else if (c == '"') b.Append("&quot;");
                else if (c == '\'') b.Append("&#39;");
                else b.Append(c);
            }
            return b.ToString();
        }

        private static string Hex(Color c)
        {
            return "#" + c.R.ToString("X2") + c.G.ToString("X2") + c.B.ToString("X2");
        }

        private static string RateTextHtml(GameModel model)
        {
            return Esc(GameModel.Fmt(model.CurrentNoteRate()) + Loc.T(" нота/с", " note/s"));
        }

        private static string Pct(double value)
        {
            if (double.IsNaN(value) || double.IsInfinity(value)) return "0";
            return Math.Max(0, Math.Min(100, value)).ToString("0", CultureInfo.InvariantCulture);
        }

        internal void RenderMenu()
        {
            if (menuBrowser == null || model == null || currentPanel == MenuKind.None) return;

            int scroll = menuScroll;
            try
            {
                if (menuBrowser.Document != null)
                {
                    object r = menuBrowser.Document.InvokeScript("getScroll");
                    int v;
                    if (r != null && int.TryParse(Convert.ToString(r, CultureInfo.InvariantCulture), out v)) scroll = v;
                }
            }
            catch { }
            menuScroll = scroll;

            string title;
            string body;
            switch (currentPanel)
            {
                case MenuKind.Inventory:
                    title = Loc.T("ИНВЕНТАРЬ", "INVENTORY");
                    body = InventoryHtml();
                    break;
                case MenuKind.Shop:
                    title = Loc.T("МАГАЗИН ГЕНЕРАТОРОВ", "GENERATOR SHOP");
                    body = ShopHtml();
                    break;
                case MenuKind.Prestige:
                    title = Loc.T("ПРЕСТИЖ", "PRESTIGE");
                    body = PrestigeHtml();
                    break;
                case MenuKind.Upgrades:
                    title = Loc.T("ПРОКАЧКА", "UPGRADES");
                    body = UpgradesHtml();
                    break;
                case MenuKind.Admin:
                    title = Loc.T("АДМИН-ПАНЕЛЬ", "ADMIN PANEL");
                    body = AdminHtml();
                    break;
                default:
                    title = Loc.T("НАСТРОЙКИ И УПРАВЛЕНИЕ", "SETTINGS & CONTROLS");
                    body = SettingsHtml();
                    break;
            }

            string html =
                "<!doctype html><html><head><meta http-equiv='X-UA-Compatible' content='IE=edge'>" +
                "<meta http-equiv='Content-Type' content='text/html; charset=utf-8'>" +
                "<style>" + MenuCss() + "</style></head><body onload='restoreScroll(" + scroll + ")'>" +
                "<div id='panel'>" +
                "<div id='head'><div class='brand'>CASHFLOW <span>REBORN 3D</span></div>" +
                "<div class='stats'>" + StatsHtml() + "</div>" +
                "<button class='close' onclick='window.external.Close()'>X</button></div>" +
                "<div id='tabs'>" + TabsHtml() + "</div>" +
                "<div id='content'>" + body + "</div>" +
                "<div id='foot'>" + Esc(title) + " &bull; " +
                Esc(Loc.T("ESC / X — закрыть, 1–6 — вкладки", "ESC / X — close, 1–6 — tabs")) + "</div>" +
                "</div><script type='text/javascript'>" + MenuScript() + "</script></body></html>";
            menuBrowser.DocumentText = html;
        }

        private string StatsHtml()
        {
            return "<b>" + Esc(GameModel.N(model.Money)) + "</b> &bull; +" +
                   Esc(GameModel.Fmt(model.TotalIncome())) + "/s<br>" +
                   Esc(Loc.T("Ур. ", "Lv. ")) + model.Level + " &bull; " +
                   model.PlacedCount() + "/" + model.MaxGens() + " &bull; x" +
                   Esc(GameModel.FmtMult(model.Mult));
        }

        private string TabsHtml()
        {
            string[] labels = new string[]
            {
                Loc.T("Инвентарь", "Inventory"),
                Loc.T("Магазин", "Shop"),
                Loc.T("Престиж", "Prestige"),
                Loc.T("Прокачка", "Upgrades"),
                Loc.T("Настройки", "Settings"),
                Loc.T("Админ", "Admin")
            };
            StringBuilder b = new StringBuilder();
            for (int i = 0; i < labels.Length; i++)
            {
                bool active = (int)currentPanel == i + 1;
                b.Append("<button class='tab").Append(active ? " active" : "").Append("'")
                 .Append(" onclick='window.external.OpenTab(").Append(i + 1).Append(")'>")
                 .Append(Esc(labels[i])).Append("</button>");
            }
            return b.ToString();
        }

        private string InventoryHtml()
        {
            StringBuilder b = new StringBuilder();
            b.Append("<div class='hint'>").Append(Esc(Loc.T(
                "«Установить» → кликай по карте и ставь несколько подряд. ПКМ/ESC — отмена.",
                "Install → keep clicking the map to place several. RMB/ESC — cancel."))).Append("</div>");
            List<int> types = new List<int>(model.Inventory.Keys);
            types.Sort();
            if (types.Count == 0)
            {
                b.Append("<div class='empty'>").Append(Esc(Loc.T(
                    "Пусто. Открой магазин и купи генератор.",
                    "Empty. Open the shop and buy a generator."))).Append("</div>");
            }
            foreach (int t in types)
            {
                GenType gt = GenTypes.Items[t];
                double noteVal = Math.Max(1, Math.Floor(gt.Income * model.PrestigeMult() * model.Mult));
                b.Append("<div class='row'>")
                 .Append("<div class='rowmain'><div class='name' style='color:").Append(Hex(gt.Color)).Append("'>")
                 .Append(Esc(gt.DisplayName)).Append("</div>")
                 .Append("<div class='sub'>x").Append(model.Inventory[t]).Append(" &bull; ")
                 .Append(GameModel.FmtInt(noteVal)).Append(" ")
                 .Append(Esc(Loc.T("долл./нота • ", "dollars/note • ")))
                 .Append(RateTextHtml(model)).Append("</div>")
                 .Append("</div>")
                 .Append("<div class='actions'><button class='act' onclick='window.external.Install(")
                 .Append(t).Append(")'>").Append(Esc(Loc.T("Установить", "Install"))).Append("</button></div></div>");
            }
            return b.ToString();
        }

        private string ShopHtml()
        {
            StringBuilder b = new StringBuilder();
            b.Append("<div class='list'>");
            for (int i = 0; i < GenTypes.Items.Length; i++)
            {
                GenType gt = GenTypes.Items[i];
                double cost = model.Cost(i);
                double noteVal = model.BaseNoteValue(i);
                int owned = model.InvCount(i);
                int bought = model.BoughtCount(i);
                int max = model.MaxBuy(i);
                bool can1 = max >= 1;
                bool can10 = max >= 10;
                bool canMax = max > 0;
                b.Append("<div class='row'>")
                 .Append("<div class='rowmain'><div class='name' style='color:").Append(Hex(gt.Color)).Append("'>")
                 .Append(Esc(gt.DisplayName))
                 .Append(" <span class='owned'>x").Append(owned).Append("</span></div>")
                 .Append("<div class='sub'>").Append(Esc(GameModel.N(cost))).Append(" &bull; ")
                 .Append(GameModel.FmtInt(noteVal)).Append(" ")
                 .Append(Esc(Loc.T("долл./нота • ", "dollars/note • ")))
                 .Append(RateTextHtml(model))
                 .Append(" &bull; ").Append(Esc(Loc.T("куплено ", "bought "))).Append(bought).Append("</div>")
                 .Append("</div>")
                 .Append("<div class='actions'>")
                 .Append("<button class='mini").Append(can1 ? "" : " off").Append("'")
                 .Append(can1 ? " onclick='window.external.Buy(" + i + ")'" : " disabled='disabled'")
                 .Append(">x1</button>")
                 .Append("<button class='mini").Append(can10 ? "" : " off").Append("'")
                 .Append(can10 ? " onclick='window.external.Buy10(" + i + ")'" : " disabled='disabled'")
                 .Append(">x10</button>")
                 .Append("<button class='mini").Append(canMax ? "" : " off").Append("'")
                 .Append(canMax ? " onclick='window.external.BuyMax(" + i + ")'" : " disabled='disabled'")
                 .Append(">MAX</button>")
                 .Append("</div></div>");
            }
            b.Append("</div>");
            return b.ToString();
        }

        private string PrestigeHtml()
        {
            int previewPts = Math.Max(1, model.Level / 10 + model.PrestigeCount / 5);
            double nextMult = 1.0 + (model.PrestigeCount + previewPts) * 0.5;
            double levelPct = model.Level * 100.0 / GameModel.PrestigeLevel;
            double moneyPct = model.Money * 100.0 / GameModel.PrestigePrice;
            bool can = model.CanPrestige();
            StringBuilder b = new StringBuilder();
            b.Append("<div class='block'>")
             .Append("<div class='kv'><span>").Append(Esc(Loc.T("Уровень", "Level"))).Append("</span><b>")
             .Append(model.Level).Append(" / ").Append(GameModel.PrestigeLevel).Append("</b></div>")
             .Append("<div class='bar'><div class='fill green' style='width:").Append(Pct(levelPct)).Append("%'></div></div>")
             .Append("<div class='kv'><span>").Append(Esc(Loc.T("Деньги", "Money"))).Append("</span><b>")
             .Append(Esc(GameModel.N(model.Money))).Append(" / ").Append(Esc(GameModel.N(GameModel.PrestigePrice))).Append("</b></div>")
             .Append("<div class='bar'><div class='fill gold' style='width:").Append(Pct(moneyPct)).Append("%'></div></div>")
             .Append("<div class='kv'><span>").Append(Esc(Loc.T("Сейчас", "Current"))).Append("</span><b>x")
             .Append(Esc(GameModel.Fmt(model.PrestigeMult()))).Append(" (").Append(model.PrestigeCount)
             .Append(" ").Append(Esc(Loc.T("очк.", "pts"))).Append(")</b></div>")
             .Append("<div class='kv'><span>").Append(Esc(Loc.T("После престижа", "After prestige"))).Append("</span><b>+")
             .Append(previewPts).Append(" ").Append(Esc(Loc.T("очк. → x", "pts → x")))
             .Append(Esc(GameModel.Fmt(nextMult))).Append("</b></div>")
             .Append("<div class='dim'>").Append(Esc(Loc.T(
                 "Сбросит доллары, уровень, генераторы и инвентарь. Очки прокачки и престиж-апгрейды останутся.",
                 "Resets dollars, level, generators and inventory. Upgrade points and prestige upgrades stay."))).Append("</div></div>");
            b.Append("<button class='big").Append(can ? "" : " off").Append("'")
             .Append(can ? " onclick='window.external.DoPrestige()'" : " disabled='disabled'")
             .Append(">").Append(Esc(Loc.T("СДЕЛАТЬ ПРЕСТИЖ", "DO PRESTIGE"))).Append("</button>");
            return b.ToString();
        }

        private string UpgradesHtml()
        {
            StringBuilder b = new StringBuilder();
            b.Append("<div class='block'>")
             .Append("<div class='kv'><span>").Append(Esc(Loc.T("Очки уровня", "Level points"))).Append("</span><b>")
             .Append(model.LevelPoints).Append("</b></div>")
             .Append("<div class='kv'><span>").Append(Esc(Loc.T("Очки престижа", "Prestige points"))).Append("</span><b>")
             .Append(model.Prestige).Append("</b></div>")
             .Append("<div class='kv'><span>").Append(Esc(Loc.T("Поток", "Flow"))).Append("</span><b>")
             .Append(RateTextHtml(model)).Append("</b></div>")
             .Append("<div class='kv'><span>").Append(Esc(Loc.T("Опыт", "XP"))).Append("</span><b>+")
             .Append((model.XpBonus * 100).ToString("0", CultureInfo.InvariantCulture)).Append("%</b></div>")
             .Append("<div class='kv'><span>").Append(Esc(Loc.T("Шанс/нота (×стак)", "Chance/note (×stack)"))).Append("</span><b>")
             .Append((model.NoteBoostChance() * 100).ToString("0.0", CultureInfo.InvariantCulture)).Append("%</b></div>")
             .Append("</div>");

            AppendUpgradeCard(b, Loc.T("ОЧКИ УРОВНЯ", "LEVEL POINTS"), 0,
                Loc.T("Нотки/сек +1", "Notes/sec +1"),
                Loc.T("Ускоряет поток ноток. Максимум 10 нот/сек.", "Speeds up the note flow. Maximum 10 notes/sec."),
                model.LevelUpgradeCost(0), model.LevelPoints, model.LevelUpg[0], true);
            AppendUpgradeCard(b, null, 1,
                Loc.T("Опыт +50%", "XP +50%"),
                Loc.T("Быстрее открываются новые очки уровня.", "New level points arrive faster."),
                model.LevelUpgradeCost(1), model.LevelPoints, model.LevelUpg[1], true);
            AppendUpgradeCard(b, Loc.T("ОЧКИ ПРЕСТИЖА", "PRESTIGE POINTS"), 0,
                Loc.T("Нотки/сек +2", "Notes/sec +2"),
                Loc.T("Сильнее ускоряет поток. Максимум 10 нот/сек.", "Speeds up the flow more. Maximum 10 notes/sec."),
                model.PrestigeUpgradeCost(0), model.Prestige, model.PrestigeUpg[0], false);
            AppendUpgradeCard(b, null, 1,
                Loc.T("Шанс бонуса +0.5%", "Boost chance +0.5%"),
                Loc.T("Чаще выпадает постоянный множитель.", "The permanent multiplier rolls more often."),
                model.PrestigeUpgradeCost(1), model.Prestige, model.PrestigeUpg[1], false);

            b.Append("<div class='sep'></div><div class='dim'>")
             .Append(Esc(Loc.T("Только для тестирования — удалит весь прогресс.",
                               "Testing only — wipes all progress."))).Append("</div>")
             .Append("<button class='danger' onclick='window.external.TestReset()'>")
             .Append(Esc(Loc.T("ТЕСТОВЫЙ СБРОС ПРОГРЕССА", "TEST PROGRESS RESET"))).Append("</button>");
            return b.ToString();
        }

        private void AppendUpgradeCard(StringBuilder b, string header, int kind, string title, string desc,
                                       int cost, int points, int level, bool levelUpgrade)
        {
            if (header != null) b.Append("<div class='section'>").Append(Esc(header)).Append("</div>");
            bool can = points >= cost;
            b.Append("<div class='card'><div class='cardhead'><span class='cardtitle'>")
             .Append(Esc(title)).Append("</span><span class='pill'>Lv. ").Append(level).Append("</span></div>")
             .Append("<div class='cardsub'>").Append(Esc(desc)).Append("</div>")
             .Append("<button class='up").Append(can ? "" : " off").Append("'")
             .Append(can ? " onclick='window.external." + (levelUpgrade ? "LevelUpgrade" : "PrestigeUpgrade") + "(" + kind + ")'"
                         : " disabled='disabled'")
             .Append(">").Append(Esc(Loc.T("Купить", "Buy"))).Append(" &mdash; ").Append(cost).Append(" ")
             .Append(Esc(Loc.T("очк.", "pts"))).Append("</button></div>");
        }

        private string AdminHtml()
        {
            StringBuilder b = new StringBuilder();
            b.Append("<div class='hint'>").Append(Esc(Loc.T(
                "Только для тестирования. Всё выдаётся мгновенно и сохраняется в файл.",
                "Testing only. Everything is granted instantly and saved."))).Append("</div>");

            b.Append("<div class='admin-group'><div class='admin-title'>")
             .Append(Esc(Loc.T("ДЕНЬГИ", "MONEY"))).Append("</div><div class='admin-grid'>");
            b.Append("<button class='act' onclick='window.external.AdminMoney(0)'>+1K $</button>");
            b.Append("<button class='act' onclick='window.external.AdminMoney(1)'>+1M $</button>");
            b.Append("<button class='act' onclick='window.external.AdminMoney(2)'>+1B $</button>");
            b.Append("</div></div>");

            b.Append("<div class='admin-group'><div class='admin-title'>")
             .Append(Esc(Loc.T("МНОЖИТЕЛЬ", "MULTIPLIER"))).Append("</div><div class='admin-grid'>");
            b.Append("<button class='act' onclick='window.external.AdminMult(0)'>+0.10</button>");
            b.Append("<button class='act' onclick='window.external.AdminMult(1)'>+1</button>");
            b.Append("<button class='act' onclick='window.external.AdminMult(2)'>+10</button>");
            b.Append("<button class='act' onclick='window.external.AdminMult(3)'>")
             .Append(Esc(Loc.T("Сброс в 1", "Reset to 1"))).Append("</button>");
            b.Append("</div></div>");

            b.Append("<div class='admin-group'><div class='admin-title'>")
             .Append(Esc(Loc.T("ОЧКИ И УРОВЕНЬ", "POINTS & LEVEL"))).Append("</div><div class='admin-grid'>");
            b.Append("<button class='act' onclick='window.external.AdminPoints(0)'>")
             .Append(Esc(Loc.T("+1 очко уровня", "+1 level point"))).Append("</button>");
            b.Append("<button class='act' onclick='window.external.AdminPoints(1)'>")
             .Append(Esc(Loc.T("+1 очко престижа", "+1 prestige point"))).Append("</button>");
            b.Append("<button class='act' onclick='window.external.AdminPoints(2)'>")
             .Append(Esc(Loc.T("+1 уровень", "+1 level"))).Append("</button>");
            b.Append("<button class='act' onclick='window.external.AdminPoints(3)'>")
             .Append(Esc(Loc.T("+1000 опыта", "+1000 XP"))).Append("</button>");
            b.Append("</div></div>");

            b.Append("<div class='admin-group'><div class='admin-title'>")
             .Append(Esc(Loc.T("ГЕНЕРАТОРЫ", "GENERATORS"))).Append("</div><div class='admin-grid'>");
            b.Append("<button class='act' onclick='window.external.AdminStock(0)'>")
             .Append(Esc(Loc.T("+1 каждого типа", "+1 of each type"))).Append("</button>");
            b.Append("<button class='act' onclick='window.external.AdminStock(1)'>")
             .Append(Esc(Loc.T("+10 каждого типа", "+10 of each type"))).Append("</button>");
            b.Append("<button class='act' onclick='window.external.AdminStock(2)'>")
             .Append(Esc(Loc.T("+100 каждого типа", "+100 of each type"))).Append("</button>");
            b.Append("<button class='act' onclick='window.external.AdminClearNotes()'>")
             .Append(Esc(Loc.T("Очистить нотки", "Clear notes"))).Append("</button>");
            b.Append("</div></div>");
            return b.ToString();
        }

        private string SettingsHtml()
        {
            StringBuilder b = new StringBuilder();
            b.Append("<div class='block'>");
            string[] lines = Loc.T(
                "WASD — идти|Space — прыжок (2 блока)|Наступи на нотку — собрать доллары|T — забрать генератор|" +
                "I/B/P/U — окна|1–6 — вкладки в меню|Инвентарь → Установить → несколько кликов|" +
                "ЛКМ/ПКМ — камера|Колесо — зум|R — сбросить камеру|F8 — режим рендера (перезапуск)",
                "WASD — walk|Space — jump (2 blocks)|Step on a note — collect dollars|T — take generator|" +
                "I/B/P/U — panels|1–6 — menu tabs|Inventory → Install → keep clicking|" +
                "LMB/RMB — camera|Wheel — zoom|R — reset camera|F8 — render mode (restart)")
                .Split('|');
            for (int i = 0; i < lines.Length; i++)
            {
                if (i > 0) b.Append("<br>");
                b.Append(Esc(lines[i]));
            }
            b.Append("</div>");
            b.Append("<div class='kv'><span>").Append(Esc(Loc.T("Звук", "Sound"))).Append("</span><b>")
             .Append(soundEnabled ? Esc(Loc.T("вкл", "on")) : Esc(Loc.T("выкл", "off"))).Append("</b></div>");
            b.Append("<button class='actwide' onclick='window.external.ToggleSound()'>")
             .Append(Esc(Loc.T("Переключить звук", "Toggle sound"))).Append("</button>");
            b.Append("<button class='actwide' onclick='window.external.ResetCamera()'>")
             .Append(Esc(Loc.T("Сбросить камеру", "Reset camera"))).Append("</button>");
            b.Append("<button class='actwide' onclick='window.external.Save()'>")
             .Append(Esc(Loc.T("Сохранить", "Save"))).Append("</button>");
            b.Append("<button class='actwide' onclick='window.external.Folder()'>")
             .Append(Esc(Loc.T("Открыть папку сохранения", "Open save folder"))).Append("</button>");
            b.Append("<button class='actwide' onclick='window.external.Language()'>")
             .Append(Esc(Loc.T("ЯЗЫК RU / EN", "LANGUAGE RU / EN"))).Append("</button>");
            b.Append("<button class='danger' onclick='window.external.NewGame()'>")
             .Append(Esc(Loc.T("Новая игра", "New game"))).Append("</button>");
            b.Append("<div class='status'>").Append(Esc(saveStatusText)).Append("</div>");
            b.Append("<div class='dim'>").Append(Esc(GamePaths.DataDir)).Append("</div>");
            return b.ToString();
        }

        private static string MenuScript()
        {
            return
                "function getScroll(){var c=document.getElementById('content');return c?String(c.scrollTop):'0';}" +
                "function restoreScroll(v){var c=document.getElementById('content');if(c)c.scrollTop=v;}" +
                "document.onkeydown=function(e){var k=e.keyCode||e.which;" +
                "if(k===27){window.external.Close();return false;}" +
                "if(k>=49&&k<=54){window.external.OpenTab(k-48);return false;}};";
        }

        private static string MenuCss()
        {
            return
                "*{box-sizing:border-box;}" +
                "html,body{margin:0;padding:0;width:100%;height:100%;overflow:hidden;background:#2b3527;" +
                "font-family:'Roboto',Tahoma,sans-serif;color:#edf3e3;letter-spacing:0.2px;}" +
                "#panel{position:absolute;left:0;top:0;right:0;bottom:0;" +
                "background:#2b3527;border-right:2px solid #9bb56d;}" +
                "#head{position:absolute;left:0;right:0;top:0;height:58px;padding:8px 10px;" +
                "background:#232d20;border-bottom:2px solid #9bb56d;}" +
                ".brand{float:left;font-size:17px;font-weight:bold;color:#ffd782;letter-spacing:0.5px;}" +
                ".brand span{color:#a8d878;font-size:10px;letter-spacing:1px;}" +
                ".stats{float:right;margin-right:38px;text-align:right;font-size:10px;color:#a8bdc8;line-height:1.5;}" +
                ".stats b{color:#8cffb0;}" +
                "button{cursor:pointer;font-family:'Roboto',Tahoma,sans-serif;font-weight:bold;}" +
                ".close{position:absolute;right:6px;top:12px;width:28px;height:26px;color:#eef6df;" +
                "background:#4b6039;border:1px solid #9abe78;}" +
                ".close:hover{background:#66864b;}" +
                "#tabs{position:absolute;left:0;right:0;top:58px;height:34px;padding:4px 6px;" +
                "background:#1f291c;border-bottom:1px solid #6f8d50;}" +
                ".tab{width:15.5%;height:24px;padding:2px 1px;margin:0 0.4%;color:#b8cbb0;background:#324129;" +
                "border:1px solid #5d7649;font-size:10px;}" +
                ".tab:hover{background:#3f5336;}" +
                ".tab.active{color:#fff6d2;background:#728c52;border-color:#b5d486;}" +
                "#content{position:absolute;left:0;right:0;top:92px;bottom:26px;overflow:auto;padding:8px 10px;}" +
                "#foot{position:absolute;left:0;right:0;bottom:0;height:26px;padding:6px 10px;" +
                "background:#232d20;border-top:1px solid #5d7649;font-size:9px;color:#82959f;}" +
                ".hint{font-size:10px;line-height:1.5;color:#9fb6c8;margin-bottom:8px;}" +
                ".block{font-size:11px;line-height:1.55;color:#c2d4df;margin-bottom:8px;}" +
                ".dim{font-size:9px;color:#82959f;margin:6px 0;line-height:1.45;}" +
                ".section{font-size:10px;font-weight:bold;color:#ffd782;margin:10px 0 4px 0;}" +
                ".list{max-height:none;overflow:auto;}" +
                ".row{background:#31402c;border:1px solid #708e50;padding:6px 8px;margin:4px 0;overflow:hidden;}" +
                ".rowmain{float:left;width:262px;}" +
                ".actions{float:right;width:118px;text-align:right;padding-top:2px;}" +
                ".row:after{content:'';display:block;clear:both;}" +
                ".name{font-size:12px;font-weight:bold;}" +
                ".owned{font-size:9px;color:#a8d878;font-weight:normal;}" +
                ".sub{font-size:10px;color:#8cffa8;margin-top:2px;}" +
                ".desc{font-size:9px;color:#7890a8;margin-top:2px;}" +
                ".empty{padding:24px;text-align:center;color:#7288a0;font-size:11px;}" +
                ".act{width:96px;padding:8px 3px;color:#f4faeb;border:1px solid #9abe78;background:#4b6039;font-size:10px;}" +
                ".admin-group{margin:8px 0;overflow:hidden;}" +
                ".admin-title{font-size:10px;font-weight:bold;color:#ffd782;margin:0 0 5px 0;padding-bottom:3px;border-bottom:1px solid #5d7649;}" +
                ".admin-grid{font-size:0;}" +
                ".admin-grid .act{display:inline-block;width:48%;margin:0 2% 6px 0;vertical-align:top;font-size:10px;}" +
                ".admin-grid .act:nth-child(2n){margin-right:0;}" +
                ".act:hover,.up:hover,.big:hover,.actwide:hover{background:#648550;}" +
                ".mini{width:42px;padding:5px 1px;margin:1px;color:#f4faeb;border:1px solid #9abe78;background:#466038;font-size:9px;}" +
                ".mini:hover{background:#648550;}" +
                ".act.off,.up.off,.mini.off,.big.off{color:#899888;background:#394434;cursor:default;}" +
                ".actwide,.big,.danger{display:block;width:100%;padding:8px;margin:5px 0;color:#f4faeb;" +
                "border:1px solid #9abe78;background:#466038;font-size:11px;}" +
                ".danger{border-color:#c07a6a;background:#6b3b32;color:#ffd8cc;}" +
                ".danger:hover{background:#8a4d40;}" +
                ".sep{height:1px;background:#708e50;margin:10px 0 8px 0;}" +
                ".kv{font-size:10px;color:#a8bdc8;margin:3px 0;}" +
                ".kv span{float:left;}" +
                ".kv b{float:right;color:#e6f0d8;}" +
                ".kv:after{content:'';display:block;clear:both;}" +
                ".bar{height:6px;background:#172014;border:1px solid #536b45;margin:2px 0 7px 0;}" +
                ".fill{height:4px;}" +
                ".fill.green{background:#69c76f;}" +
                ".fill.gold{background:#e0b44f;}" +
                ".card{background:#2c3a2a;border:1px solid #708e50;padding:7px 9px;margin:4px 0;}" +
                ".cardhead{overflow:hidden;}" +
                ".cardtitle{float:left;font-size:11px;font-weight:bold;color:#e6f0d8;}" +
                ".pill{float:right;font-size:9px;color:#ffd782;}" +
                ".cardsub{font-size:9px;color:#8fa4b2;margin:3px 0 6px 0;}" +
                ".up{width:100%;padding:6px;color:#f4faeb;border:1px solid #9abe78;background:#466038;font-size:10px;}" +
                ".status{font-size:9px;color:#8cffa8;margin:6px 0 2px 0;min-height:12px;}";
        }
    }
}
