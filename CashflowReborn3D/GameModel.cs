using System;
using System.Collections.Generic;
using System.Globalization;
using System.Windows.Media;

namespace CashflowReborn3D
{
    public partial class GameModel
    {
        public const int Size = 100;
        public const int Center = 50;
        public const double PrestigePrice = 2000000;
        public const int PrestigeLevel = 20;
        // Every generator makes the same number of notes per second. Better
        // generators only raise the dollar value of each note.
        public const double NotesPerSecond = 0.5;
        // Upgrades can raise the flow, but never past 10 notes/sec per generator.
        // This also clamps legacy saves that stored huge noteRate values.
        public const double MaxNoteRateBonus = 9.5;

        public double Money;
        public double Lifetime;
        public double RunMoney;
        public int Level;
        public double Xp;
        public int Prestige;
        public int PrestigeCount;
        public int LevelPoints;
        public double XpBonus;
        public double NoteRateBonus;
        public double BoostChanceBonus;
        public int[] LevelUpg;
        public int[] PrestigeUpg;
        public string Language;
        public bool Sound;
        public double CameraTheta;
        public double CameraPhi;
        public double CameraRadius;
        public double Mult;
        public double PlayerX;
        public double PlayerZ;
        public DateTime LastSeen;
        public int Revision;

        public Dictionary<string, Gen3D> Gens;
        public Dictionary<int, int> Inventory;
        public Dictionary<int, int> Bought;
        public Random Rnd;

        public Action<string, int> Log;
        public Action<string, Color> Toast;

        internal DateTime lastTick;
        internal static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

        public GameModel()
        {
            Money = 100;
            Level = 1;
            Language = Loc.English ? "en" : "ru";
            Sound = true;
            CameraTheta = 0;
            CameraPhi = 80;
            CameraRadius = 13.5;
            PlayerX = Center;
            PlayerZ = Center;
            LastSeen = DateTime.Now;
            lastTick = DateTime.Now;
            Mult = 1.0;
            LevelPoints = 0;
            XpBonus = 0;
            NoteRateBonus = 0;
            BoostChanceBonus = 0;
            LevelUpg = new int[2];
            PrestigeUpg = new int[2];
            Gens = new Dictionary<string, Gen3D>();
            Inventory = new Dictionary<int, int>();
            Bought = new Dictionary<int, int>();
            Rnd = new Random();
        }

        public static string Key(int x, int y, int z)
        {
            return x + "," + y + "," + z;
        }

        private void Say(string text, int kind)
        {
            if (Log != null) Log(text, kind);
        }

        private void Notice(string text, Color color)
        {
            if (Toast != null) Toast(text, color);
        }

        public static string Fmt(double v)
        {
            if (double.IsNaN(v) || double.IsInfinity(v)) return "0";
            double a = Math.Abs(v);
            if (a >= 1e12) return (v / 1e12).ToString("0.##", Inv) + "T";
            if (a >= 1e9) return (v / 1e9).ToString("0.##", Inv) + "B";
            if (a >= 1e6) return (v / 1e6).ToString("0.##", Inv) + "M";
            if (a >= 1e3) return (v / 1e3).ToString("0.##", Inv) + "K";
            if (a >= 100) return Math.Floor(v).ToString(Inv);
            return v.ToString("0.#", Inv);
        }

        // Notes are whole dollars only - no fractional values in the world.
        public static string FmtInt(double v)
        {
            if (double.IsNaN(v) || double.IsInfinity(v)) return "0";
            double a = Math.Abs(v);
            if (a >= 1e12) return Math.Floor(v / 1e12).ToString(Inv) + "T";
            if (a >= 1e9) return Math.Floor(v / 1e9).ToString(Inv) + "B";
            if (a >= 1e6) return Math.Floor(v / 1e6).ToString(Inv) + "M";
            if (a >= 1e3) return Math.Floor(v / 1e3).ToString(Inv) + "K";
            return Math.Floor(v).ToString(Inv);
        }

        public static string N(double v)
        {
            return Fmt(v) + " " + Loc.DollarsWord;
        }

        // Boost steps are tiny (0.01), so show two decimals for multipliers.
        public static string FmtMult(double v)
        {
            if (double.IsNaN(v) || double.IsInfinity(v)) return "1.00";
            if (v >= 1000) return Fmt(v);
            return v.ToString("0.00", Inv);
        }

        public static string FmtTime(TimeSpan t)
        {
            int min = Math.Max(0, (int)Math.Ceiling(t.TotalMinutes));
            if (min < 60) return min + Loc.T(" РјРёРЅ", " min");
            return (min / 60) + Loc.T(" С‡ ", " h ") + (min % 60) + Loc.T(" РјРёРЅ", " min");
        }

        public double PrestigeMult()
        {
            return 1.0 + PrestigeCount * 0.5;
        }

        // Upgrades speed up the flow, but it is hard-capped at 10 notes/sec.
        // Generator tier only changes the dollar value of each note.
        public double CurrentNoteRate()
        {
            double bonus = Math.Min(MaxNoteRateBonus, Math.Max(0, NoteRateBonus));
            return NotesPerSecond + bonus;
        }

        // Base chance per collected note. The more multiplier you already
        // have, the rarer and smaller the next boost.
        public double NoteBoostChance()
        {
            return Math.Min(0.25, 0.01 / (1.0 + (Mult - 1.0) * 0.35) + BoostChanceBonus);
        }

        // A whole stack is rolled once when it is actually collected.
        // Bigger stack = higher chance, capped at a guaranteed boost.
        public double NoteBoostChance(int stack)
        {
            if (stack <= 0) return 0;
            return Math.Min(1.0, NoteBoostChance() * stack);
        }

        public double NoteBoostGain()
        {
            return 0.01 / (1.0 + (Mult - 1.0) * 0.12);
        }

        private void RollNoteBoost(int notes)
        {
            if (notes <= 0) return;
            if (Rnd.NextDouble() >= NoteBoostChance(notes)) return;

            double before = Mult;
            Mult += NoteBoostGain();
            Say(Loc.T("РњРЅРѕР¶РёС‚РµР»СЊ x", "Multiplier x") + FmtMult(Mult) +
                " (+" + FmtMult(Mult - before) + ")!", 1);
        }

        public int PlacedCount()
        {
            return Gens.Count;
        }

        // Limit grows with player level and prestige points.
        public int MaxGens()
        {
            return 12 + Level + PrestigeCount * 5;
        }

        public bool CanPrestige()
        {
            return Money >= PrestigePrice && Level >= PrestigeLevel;
        }

        public double XpNeed()
        {
            return 20 + (Level - 1) * 15;
        }

        public int BoughtCount(int type)
        {
            int v;
            return Bought.TryGetValue(type, out v) ? v : 0;
        }

        public int InvCount(int type)
        {
            int v;
            return Inventory.TryGetValue(type, out v) ? v : 0;
        }

        public double CostAt(int type, int boughtIndex)
        {
            if (type < 0 || type >= GenTypes.Items.Length) return double.MaxValue;
            // The shop price is fixed per generator type. boughtIndex is kept
            // for save/UI compatibility but no longer changes the price.
            return Math.Floor(GenTypes.Items[type].Cost + 0.5);
        }

        public double Cost(int type)
        {
            return CostAt(type, BoughtCount(type));
        }

        // How many units the player can afford right now. Used by the shop's
        // MAX button; capped so a corrupt save cannot freeze the UI.
        public int MaxBuy(int type)
        {
            if (type < 0 || type >= GenTypes.Items.Length || Money <= 0) return 0;
            int bought = BoughtCount(type);
            double total = 0;
            int n = 0;
            while (n < 10000)
            {
                double next = CostAt(type, bought + n);
                if (double.IsInfinity(next) || total + next > Money) break;
                total += next;
                n++;
            }
            return n;
        }

        // Shop displays the fixed base value from the economy table.
        // Only notes on placed generators use NoteValue() with the multiplier.
        public double BaseNoteValue(int type)
        {
            if (type < 0 || type >= GenTypes.Items.Length) return 0;
            return GenTypes.Items[type].Income;
        }

        public double BaseNoteValue(Gen3D g)
        {
            return g == null ? 0 : BaseNoteValue(g.Type);
        }

        public double NoteValue(Gen3D g)
        {
            if (g == null || g.Type < 0 || g.Type >= GenTypes.Items.Length) return 0;
            return GenTypes.Items[g.Type].Income * PrestigeMult() * Mult;
        }

        public double NoteValueInt(Gen3D g)
        {
            return Math.Max(1, Math.Floor(NoteValue(g)));
        }

        public double PendingDollars(Gen3D g)
        {
            if (g == null) return 0;
            return Math.Floor(g.Notes) * NoteValueInt(g);
        }

        public double GenIncome(Gen3D g)
        {
            return CurrentNoteRate() * NoteValue(g);
        }

        public double TotalIncome()
        {
            double s = 0;
            foreach (Gen3D g in Gens.Values) s += GenIncome(g);
            return s;
        }

        public double TotalNotesWaiting()
        {
            double s = 0;
            foreach (Gen3D g in Gens.Values) s += g.Notes;
            return s;
        }

        public void AddXp(double amount)
        {
            Xp += amount * (1.0 + XpBonus);
            while (Xp >= XpNeed())
            {
                Xp -= XpNeed();
                Level++;
                LevelPoints++;
                Say(Loc.T("РќРѕРІС‹Р№ СѓСЂРѕРІРµРЅСЊ ", "New level ") + Level +
                    Loc.T(" вЂў +1 РѕС‡РєРѕ РїСЂРѕРєР°С‡РєРё", " вЂў +1 upgrade point"), 1);
                if (Level % 5 == 0) Notice(Loc.T("РЈР РћР’Р•РќР¬ ", "LEVEL ") + Level, Color.FromRgb(123, 231, 255));
            }
        }

        public int LevelUpgradeCost(int kind)
        {
            if (kind < 0 || kind >= LevelUpg.Length) return int.MaxValue;
            return 1 + LevelUpg[kind];
        }

        public int PrestigeUpgradeCost(int kind)
        {
            if (kind < 0 || kind >= PrestigeUpg.Length) return int.MaxValue;
            return 1 + PrestigeUpg[kind];
        }

        public bool BuyLevelUpgrade(int kind)
        {
            int cost = LevelUpgradeCost(kind);
            if (cost == int.MaxValue || LevelPoints < cost) return false;
            LevelPoints -= cost;
            LevelUpg[kind]++;
            if (kind == 0) NoteRateBonus += 1.0;
            else if (kind == 1) XpBonus += 0.5;
            Revision++;
            Say(Loc.T("РџСЂРѕРєР°С‡РєР° СѓСЂРѕРІРЅСЏ РєСѓРїР»РµРЅР°.", "Level upgrade bought."), 3);
            return true;
        }

        public bool BuyPrestigeUpgrade(int kind)
        {
            int cost = PrestigeUpgradeCost(kind);
            if (cost == int.MaxValue || Prestige < cost) return false;
            Prestige -= cost;
            PrestigeUpg[kind]++;
            if (kind == 0) NoteRateBonus += 2.0;
            else if (kind == 1) BoostChanceBonus += 0.005;
            Revision++;
            Say(Loc.T("РџСЂРµСЃС‚РёР¶-РїСЂРѕРєР°С‡РєР° РєСѓРїР»РµРЅР°.", "Prestige upgrade bought."), 3);
            return true;
        }

        public void TestReset()
        {
            Money = 100;
            Lifetime = 0;
            RunMoney = 0;
            Level = 1;
            Xp = 0;
            Prestige = 0;
            PrestigeCount = 0;
            LevelPoints = 0;
            XpBonus = 0;
            NoteRateBonus = 0;
            BoostChanceBonus = 0;
            Mult = 1.0;
            LevelUpg = new int[2];
            PrestigeUpg = new int[2];
            Gens.Clear();
            Inventory.Clear();
            Bought.Clear();
            PlayerX = Center;
            PlayerZ = Center;
            lastTick = DateTime.Now;
            LastSeen = DateTime.Now;
            Revision++;
            Say(Loc.T("РўРµСЃС‚РѕРІС‹Р№ СЃР±СЂРѕСЃ РїСЂРѕРіСЂРµСЃСЃР°.", "Test progress reset."), 3);
        }

        public bool Buy(int type, int count)
        {
            if (type < 0 || type >= GenTypes.Items.Length || count <= 0) return false;
            if (count > 10000) count = 10000;
            int bought = BoughtCount(type);
            double total = 0;
            for (int i = 0; i < count; i++)
                total += CostAt(type, bought + i);
            if (Money < total)
            {
                Say(Loc.T("РќРµ С…РІР°С‚Р°РµС‚ ", "Not enough ") + N(total - Money) + Loc.T(" РЅР° ", " for ") + GenTypes.Items[type].DisplayName + ".", 2);
                return false;
            }
            Money -= total;
            Lifetime += total;
            RunMoney += total;
            if (Inventory.ContainsKey(type)) Inventory[type] += count;
            else Inventory[type] = count;
            Bought[type] = bought + count;
            AddXp(count * 2);
            Revision++;
            Say(Loc.T("РљСѓРїР»РµРЅРѕ ", "Bought ") + GenTypes.Items[type].DisplayName + " x" + count + ". " +
                Loc.T("РћС‚РєСЂРѕР№ РёРЅРІРµРЅС‚Р°СЂСЊ Рё РЅР°Р¶РјРё В«РЈСЃС‚Р°РЅРѕРІРёС‚СЊВ».", "Open inventory and press Install."), 1);
            return true;
        }

        public bool Place(int x, int y, int z, int type)
        {
            if (x < 0 || x >= Size || z < 0 || z >= Size) return false;
            y = 0;
            if (Gens.ContainsKey(Key(x, y, z)))
            {
                Say(Loc.T("Р—РґРµСЃСЊ СѓР¶Рµ СЃС‚РѕРёС‚ РіРµРЅРµСЂР°С‚РѕСЂ.", "A generator already stands here."), 0);
                return false;
            }
            if (type < 0 || type >= GenTypes.Items.Length) return false;
            if (PlacedCount() >= MaxGens())
            {
                Say(Loc.T("Р›РёРјРёС‚ СѓСЃС‚Р°РЅРѕРІР»РµРЅРЅС‹С… РіРµРЅРµСЂР°С‚РѕСЂРѕРІ: ", "Placed generator limit: ") + MaxGens() +
                    Loc.T(". РџРѕРІС‹С€Р°Р№ СѓСЂРѕРІРµРЅСЊ РёР»Рё РїСЂРµСЃС‚РёР¶.", ". Raise level or prestige."), 2);
                Notice(Loc.T("Р›РРњРРў Р“Р•РќР•Р РђРўРћР РћР’ ", "GENERATOR LIMIT ") + MaxGens(), Color.FromRgb(255, 180, 120));
                return false;
            }
            if (InvCount(type) <= 0)
            {
                Say(Loc.T("РЎРЅР°С‡Р°Р»Р° РєСѓРїРё РіРµРЅРµСЂР°С‚РѕСЂ.", "Buy a generator first."), 0);
                return false;
            }
            Inventory[type]--;
            if (Inventory[type] == 0) Inventory.Remove(type);
            Gen3D g = new Gen3D();
            g.Type = type;
            g.X = x;
            g.Y = y;
            g.Z = z;
            g.Notes = 0;
            Gens[Key(x, y, z)] = g;
            AddXp(1);
            Revision++;
            Say(Loc.T("РЈСЃС‚Р°РЅРѕРІР»РµРЅ ", "Placed ") + GenTypes.Items[type].DisplayName + " [" + x + "," + z + "].", 1);
            return true;
        }

        public Gen3D GetGen(int x, int z)
        {
            Gen3D g;
            return Gens.TryGetValue(Key(x, 0, z), out g) ? g : null;
        }

        public bool HasGen(int x, int z)
        {
            return Gens.ContainsKey(Key(x, 0, z));
        }

        public double Collect(int x, int z)
        {
            Gen3D g = GetGen(x, z);
            if (g == null) return 0;
            double notes = Math.Floor(g.Notes);
            if (notes < 1) return 0;
            RollNoteBoost((int)Math.Min(int.MaxValue, notes));
            double amount = notes * NoteValueInt(g);
            g.Notes -= notes;
            Money += amount;
            Lifetime += amount;
            RunMoney += amount;
            AddXp(1 + Math.Min(5, (int)Math.Floor(Math.Log10(amount + 1))));
            Say(Loc.T("РЎРѕР±СЂР°РЅРѕ ", "Collected ") + FmtInt(notes) + Loc.T(" РЅРѕС‚. в†’ ", " notes в†’ ") +
                N(amount) + Loc.T(" СЃ ", " from ") + GenTypes.Items[g.Type].DisplayName + ".", 3);
            Revision++;
            return amount;
        }

        public bool TakeToInventory(int x, int z)
        {
            string k = Key(x, 0, z);
            Gen3D g;
            if (!Gens.TryGetValue(k, out g)) return false;
            double pending = PendingDollars(g);
            if (pending >= 1)
            {
                double whole = Math.Floor(g.Notes);
                RollNoteBoost((int)Math.Min(int.MaxValue, whole));
                g.Notes -= whole;
                Money += pending;
                Say(Loc.T("РќР°РєРѕРїР»РµРЅРЅРѕРµ Р·Р°Р±СЂР°РЅРѕ: ", "Pending dollars taken: ") + N(pending), 1);
            }
            if (Inventory.ContainsKey(g.Type)) Inventory[g.Type]++;
            else Inventory[g.Type] = 1;
            Gens.Remove(k);
            Revision++;
            return true;
        }

        public bool Sell(int x, int z)
        {
            string k = Key(x, 0, z);
            Gen3D g;
            if (!Gens.TryGetValue(k, out g)) return false;
            double pending = PendingDollars(g);
            double whole = Math.Floor(g.Notes);
            if (whole >= 1) RollNoteBoost((int)Math.Min(int.MaxValue, whole));
            double refund = Cost(g.Type) * 0.5 + pending;
            Money += refund;
            Gens.Remove(k);
            Revision++;
            Say(Loc.T("РџСЂРѕРґР°РЅРѕ Р·Р° ", "Sold for ") + N(refund) + ".", 0);
            return true;
        }
    }
}

