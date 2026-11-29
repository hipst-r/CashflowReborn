using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace CashflowReborn3D
{
    public partial class GameModel
    {
        public string Serialize()
        {
            LastSeen = DateTime.Now;
            StringBuilder sb = new StringBuilder();
            sb.AppendLine("v=8");
            sb.AppendLine("money=" + Money.ToString("R", Inv));
            sb.AppendLine("lifetime=" + Lifetime.ToString("R", Inv));
            sb.AppendLine("run=" + RunMoney.ToString("R", Inv));
            sb.AppendLine("xp=" + Xp.ToString("R", Inv));
            sb.AppendLine("level=" + Level.ToString(Inv));
            sb.AppendLine("prestige=" + Prestige.ToString(Inv));
            sb.AppendLine("prestigeCount=" + PrestigeCount.ToString(Inv));
            sb.AppendLine("levelPoints=" + LevelPoints.ToString(Inv));
            sb.AppendLine("xpBonus=" + XpBonus.ToString("R", Inv));
            sb.AppendLine("noteRate=" + NoteRateBonus.ToString("R", Inv));
            sb.AppendLine("boostBonus=" + BoostChanceBonus.ToString("R", Inv));
            sb.AppendLine("lvlUpg=" + LevelUpg[0] + ":" + LevelUpg[1]);
            sb.AppendLine("prestUpg=" + PrestigeUpg[0] + ":" + PrestigeUpg[1]);
            sb.AppendLine("mult=" + Mult.ToString("R", Inv));
            sb.AppendLine("lang=" + Language);
            sb.AppendLine("sound=" + (Sound ? "1" : "0"));
            sb.AppendLine("camTheta=" + CameraTheta.ToString("R", Inv));
            sb.AppendLine("camPhi=" + CameraPhi.ToString("R", Inv));
            sb.AppendLine("camRadius=" + CameraRadius.ToString("R", Inv));
            sb.AppendLine("px=" + PlayerX.ToString("R", Inv));
            sb.AppendLine("pz=" + PlayerZ.ToString("R", Inv));
            sb.AppendLine("lastSeen=" + LastSeen.ToString("yyyy-MM-dd HH:mm:ss", Inv));

            List<string> keys = new List<string>(Gens.Keys);
            keys.Sort(StringComparer.Ordinal);
            foreach (string k in keys)
            {
                Gen3D g = Gens[k];
                sb.AppendLine("g=" + g.X + ",0," + g.Z + "," + g.Type + "," + g.Notes.ToString("R", Inv));
            }
            foreach (KeyValuePair<int, int> kv in Inventory) sb.AppendLine("inv=" + kv.Key + ":" + kv.Value);
            foreach (KeyValuePair<int, int> kv in Bought) sb.AppendLine("bought=" + kv.Key + ":" + kv.Value);
            return sb.ToString();
        }

        public static GameModel Deserialize(string text)
        {
            GameModel m = new GameModel();
            string[] lines = text.Split(new string[] { "\r\n", "\n" }, StringSplitOptions.RemoveEmptyEntries);
            int ver = 3;
            int i;
            double d;
            DateTime dt;
            foreach (string raw in lines)
            {
                string line = raw.Trim();
                int eq = line.IndexOf('=');
                if (eq <= 0) continue;
                string key = line.Substring(0, eq);
                string val = line.Substring(eq + 1);
                switch (key)
                {
                    case "v": ver = ParseInt(val); break;
                    case "money": if (double.TryParse(val, NumberStyles.Any, Inv, out d)) m.Money = d; break;
                    case "lifetime": if (double.TryParse(val, NumberStyles.Any, Inv, out d)) m.Lifetime = d; break;
                    case "run": if (double.TryParse(val, NumberStyles.Any, Inv, out d)) m.RunMoney = d; break;
                    case "xp": if (double.TryParse(val, NumberStyles.Any, Inv, out d)) m.Xp = d; break;
                    case "level": if (int.TryParse(val, out i)) m.Level = Math.Max(1, i); break;
                    case "prestige": if (int.TryParse(val, out i)) m.Prestige = Math.Max(0, i); break;
                    case "prestigeCount": if (int.TryParse(val, out i)) m.PrestigeCount = Math.Max(0, i); break;
                    case "levelPoints": if (int.TryParse(val, out i)) m.LevelPoints = Math.Max(0, i); break;
                    case "xpBonus": if (double.TryParse(val, NumberStyles.Any, Inv, out d)) m.XpBonus = Math.Max(0, d); break;
                    case "noteRate": if (double.TryParse(val, NumberStyles.Any, Inv, out d)) m.NoteRateBonus = Math.Max(0, d); break;
                    case "boostBonus": if (double.TryParse(val, NumberStyles.Any, Inv, out d)) m.BoostChanceBonus = Math.Max(0, d); break;
                    case "lvlUpg":
                        {
                            string[] p = val.Split(':');
                            for (int k = 0; k < m.LevelUpg.Length && k < p.Length; k++)
                                m.LevelUpg[k] = Math.Max(0, ParseInt(p[k]));
                            break;
                        }
                    case "prestUpg":
                        {
                            string[] p = val.Split(':');
                            for (int k = 0; k < m.PrestigeUpg.Length && k < p.Length; k++)
                                m.PrestigeUpg[k] = Math.Max(0, ParseInt(p[k]));
                            break;
                        }
                    case "mult":
                        if (double.TryParse(val, NumberStyles.Any, Inv, out d)) m.Mult = Math.Max(1.0, d);
                        break;
                    case "lang": m.Language = val == "en" ? "en" : "ru"; break;
                    case "sound": m.Sound = val != "0"; break;
                    case "camTheta": if (double.TryParse(val, NumberStyles.Any, Inv, out d)) m.CameraTheta = d; break;
                    case "camPhi": if (double.TryParse(val, NumberStyles.Any, Inv, out d)) m.CameraPhi = d; break;
                    case "camRadius": if (double.TryParse(val, NumberStyles.Any, Inv, out d)) m.CameraRadius = d; break;
                    case "px": if (double.TryParse(val, NumberStyles.Any, Inv, out d)) m.PlayerX = ClampPos(d); break;
                    case "pz": if (double.TryParse(val, NumberStyles.Any, Inv, out d)) m.PlayerZ = ClampPos(d); break;
                    case "lastSeen": if (DateTime.TryParseExact(val, "yyyy-MM-dd HH:mm:ss", Inv, DateTimeStyles.None, out dt)) m.LastSeen = dt; break;
                    case "g":
                        {
                            string[] p = val.Split(',');
                            int x, z, t;
                            double stored = 0;
                            if (p.Length >= 5 && int.TryParse(p[0], out x) && int.TryParse(p[2], out z) &&
                                int.TryParse(p[3], out t))
                            {
                                if (ver >= 4 && double.TryParse(p[4], NumberStyles.Any, Inv, out d)) stored = d;
                                else if (ver < 4 && p.Length >= 7 && double.TryParse(p[6], NumberStyles.Any, Inv, out d)) stored = d;
                                else if (p.Length >= 5 && double.TryParse(p[4], NumberStyles.Any, Inv, out d)) stored = d;
                                if (x >= 0 && x < Size && z >= 0 && z < Size && t >= 0 && t < GenTypes.Items.Length)
                                {
                                    // v6 stores a note count. Earlier saves stored
                                    // pending dollars, so convert them back to notes.
                                    double pending = ver >= 6 ? stored : stored / GenTypes.Items[t].Income;
                                    Gen3D g = new Gen3D();
                                    g.X = x; g.Y = 0; g.Z = z; g.Type = t;
                                    g.Notes = Math.Max(0, pending);
                                    m.Gens[Key(x, 0, z)] = g;
                                }
                            }
                            break;
                        }
                    case "inv":
                        {
                            string[] p = val.Split(':');
                            if (p.Length == 2)
                            {
                                int t = ParseInt(p[0]); int c = ParseInt(p[1]);
                                if (t >= 0 && t < GenTypes.Items.Length && c > 0) m.Inventory[t] = c;
                            }
                            break;
                        }
                    case "bought":
                        {
                            string[] p = val.Split(':');
                            if (p.Length == 2)
                            {
                                int t = ParseInt(p[0]); int c = ParseInt(p[1]);
                                if (t >= 0 && t < GenTypes.Items.Length && c > 0) m.Bought[t] = c;
                            }
                            break;
                        }
                }
            }
            // Restore the rate from purchased upgrade levels so saves made
            // while the upgrade was disabled still get their speed back.
            m.NoteRateBonus = Math.Max(m.NoteRateBonus, m.LevelUpg[0] + 2 * m.PrestigeUpg[0]);
            m.Sanitize();
            m.Revision++;
            return m;
        }

        // Never let a hand-edited or interrupted save poison the simulation.
        public void Sanitize()
        {
            Money = FiniteNonNegative(Money, 25);
            Lifetime = FiniteNonNegative(Lifetime, 0);
            RunMoney = FiniteNonNegative(RunMoney, 0);
            Xp = FiniteNonNegative(Xp, 0);
            Level = Math.Max(1, Math.Min(100000, Level));
            Prestige = Math.Max(0, Math.Min(10000000, Prestige));
            PrestigeCount = Math.Max(0, Math.Min(10000000, PrestigeCount));
            LevelPoints = Math.Max(0, Math.Min(10000000, LevelPoints));
            XpBonus = FiniteNonNegative(XpBonus, 0);
            // Keep the upgrade, but clamp legacy saves that stored 45k+ so
            // the flow can never exceed GameModel.MaxNoteRateBonus.
            NoteRateBonus = Math.Min(MaxNoteRateBonus, FiniteNonNegative(NoteRateBonus, 0));
            BoostChanceBonus = FiniteNonNegative(BoostChanceBonus, 0);
            Mult = Math.Max(1.0, Finite(Mult, 1.0));
            CameraTheta = Finite(CameraTheta, 0);
            CameraPhi = Math.Max(18, Math.Min(82, Finite(CameraPhi, 80)));
            CameraRadius = Math.Max(5, Math.Min(22, Finite(CameraRadius, 13.5)));
            PlayerX = ClampPos(Finite(PlayerX, Center));
            PlayerZ = ClampPos(Finite(PlayerZ, Center));
            if (LastSeen > DateTime.Now.AddMinutes(10)) LastSeen = DateTime.Now;
            if (LevelUpg == null || LevelUpg.Length < 2) LevelUpg = new int[2];
            if (PrestigeUpg == null || PrestigeUpg.Length < 2) PrestigeUpg = new int[2];
            if (Gens == null) Gens = new Dictionary<string, Gen3D>();
            if (Inventory == null) Inventory = new Dictionary<int, int>();
            if (Bought == null) Bought = new Dictionary<int, int>();
            if (Rnd == null) Rnd = new Random();

            List<string> bad = new List<string>();
            foreach (KeyValuePair<string, Gen3D> kv in Gens)
            {
                Gen3D g = kv.Value;
                if (g == null || g.Type < 0 || g.Type >= GenTypes.Items.Length ||
                    g.X < 0 || g.X >= Size || g.Z < 0 || g.Z >= Size)
                {
                    bad.Add(kv.Key);
                    continue;
                }
                g.Y = 0;
                g.Notes = FiniteNonNegative(g.Notes, 0);
            }
            foreach (string k in bad) Gens.Remove(k);

            List<int> badInv = new List<int>();
            foreach (KeyValuePair<int, int> kv in Inventory)
                if (kv.Key < 0 || kv.Key >= GenTypes.Items.Length || kv.Value <= 0) badInv.Add(kv.Key);
            foreach (int k in badInv) Inventory.Remove(k);

            List<int> badBought = new List<int>();
            foreach (KeyValuePair<int, int> kv in Bought)
                if (kv.Key < 0 || kv.Key >= GenTypes.Items.Length || kv.Value < 0) badBought.Add(kv.Key);
            foreach (int k in badBought) Bought.Remove(k);
        }

        private static double Finite(double v, double fallback)
        {
            return double.IsNaN(v) || double.IsInfinity(v) ? fallback : v;
        }

        private static double FiniteNonNegative(double v, double fallback)
        {
            v = Finite(v, fallback);
            return v < 0 ? 0 : v;
        }

        private static double ClampPos(double d)
        {
            return Math.Max(0.5, Math.Min(99.5, d));
        }

        public static int ParseInt(string s)
        {
            int v;
            return int.TryParse(s, NumberStyles.Integer, Inv, out v) ? v : 0;
        }

        public static bool RunSelfTest(List<string> lines)
        {
            bool ok = true;
            try
            {
                GameModel m = new GameModel();
                ok &= Check(lines, Loc.T("РїСѓСЃС‚РѕР№ РґРѕС…РѕРґ = 0", "empty income = 0"), m.TotalIncome() == 0);
                ok &= Check(lines, Loc.T("РїРѕРєСѓРїРєР° common", "buy common"), m.Buy(0, 1) && m.InvCount(0) == 1);
                m.Money = 1000;
                double baseCost = m.Cost(0);
                ok &= Check(lines, Loc.T("Fixed price", "fixed price"),
                            m.Buy(0, 1) && m.Cost(0) == baseCost && m.InvCount(0) == 2);
                Gen3D noteLow = new Gen3D(); noteLow.Type = 0;
                Gen3D noteHigh = new Gen3D(); noteHigh.Type = 1;
                ok &= Check(lines, "Better note value", m.NoteValueInt(noteHigh) > m.NoteValueInt(noteLow));
                ok &= Check(lines, "New economy prices",
                            GenTypes.Items[0].Cost == 50 && GenTypes.Items[1].Cost == 100 &&
                            GenTypes.Items[2].Cost == 250 && GenTypes.Items[10].Cost == 100000 &&
                            GenTypes.Items[11].Cost == 250000 && GenTypes.Items[19].Cost == 100000000 &&
                            GenTypes.Items[23].Cost == 2500000000);
                ok &= Check(lines, "New economy note values",
                            GenTypes.Items[0].Income == 2 && GenTypes.Items[1].Income == 3 &&
                            GenTypes.Items[2].Income == 4 && GenTypes.Items[3].Income == 5 &&
                            GenTypes.Items[4].Income == 7 && GenTypes.Items[5].Income == 9 &&
                            GenTypes.Items[11].Income == 25 && GenTypes.Items[12].Income == 30 &&
                            GenTypes.Items[19].Income == 150 && GenTypes.Items[20].Income == 200 &&
                            GenTypes.Items[23].Income == 425);

                ok &= Check(lines, "Base note rate is one per two seconds",
                            Math.Abs(new GameModel().CurrentNoteRate() - 0.5) < 0.0001);
                GameModel rateCheck = new GameModel();
                rateCheck.NoteRateBonus = 45000;
                ok &= Check(lines, "Note rate capped at ten", Math.Abs(rateCheck.CurrentNoteRate() - 10.0) < 0.0001);
                GameModel legacyRate = Deserialize("v=8\nnoteRate=45000\n");
                ok &= Check(lines, "Legacy note rate clamped", Math.Abs(legacyRate.CurrentNoteRate() - 10.0) < 0.0001);
                GameModel upgradedRate = Deserialize("v=8\nlvlUpg=4:0\nprestUpg=0:0\n");
                ok &= Check(lines, "Upgraded rate restored from levels", Math.Abs(upgradedRate.CurrentNoteRate() - 4.5) < 0.0001);

                GameModel flow = new GameModel();
                Gen3D commonG = new Gen3D(); commonG.X = 10; commonG.Z = 10; commonG.Type = 0;
                Gen3D mythicG = new Gen3D(); mythicG.X = 11; mythicG.Z = 11; mythicG.Type = 5;
                flow.Gens[GameModel.Key(10, 0, 10)] = commonG;
                flow.Gens[GameModel.Key(11, 0, 11)] = mythicG;
                DateTime flowNow = DateTime.Now;
                flow.lastTick = flowNow.AddSeconds(-1);
                flow.TickNotes(flowNow);
                ok &= Check(lines, "Same note rate for every tier",
                            Math.Abs(commonG.Notes - mythicG.Notes) < 0.0001 && commonG.Notes <= 0.5001);

                GameModel many = new GameModel();
                many.Money = 100000;
                int max = many.MaxBuy(0);
                ok &= Check(lines, Loc.T("РїРѕРєСѓРїРєР° MAX", "MAX buy"),
                            max > 2 && many.Buy(0, max) && many.InvCount(0) == max);
                ok &= Check(lines, Loc.T("РЅРѕС‚РєР° С‚РѕР»СЊРєРѕ С†РµР»Р°СЏ", "whole notes only"), GameModel.FmtInt(12.9) == "12");
                ok &= Check(lines, Loc.T("СѓСЃС‚Р°РЅРѕРІРєР° РЅР° РєР°СЂС‚Сѓ", "place on map"), m.Place(50, 0, 50, 0) && m.GetGen(50, 50) != null);
                m.TickNotes(DateTime.Now.AddSeconds(5));
                ok &= Check(lines, Loc.T("РґРѕР»Р»Р°СЂС‹ РєРѕРїСЏС‚СЃСЏ", "dollars accumulate"), m.GetGen(50, 50).Notes > 0);
                double got = m.Collect(50, 50);
                ok &= Check(lines, Loc.T("СЃР±РѕСЂ РґР°С‘С‚ РґРѕР»Р»Р°СЂС‹", "collect gives dollars"), got > 0 && m.GetGen(50, 50).Notes < 1);
                ok &= Check(lines, Loc.T("РЅРµС‚ Р°РІС‚Рѕ-СЃР±РѕСЂР°", "no auto collect"), m.Collect(50, 50) == 0);

                GameModel low = new GameModel();
                low.Money = 1e9;
                low.Buy(0, 1);
                low.Place(50, 0, 50, 0);
                GameModel high = new GameModel();
                high.Money = 1e9;
                high.Buy(1, 1);
                high.Place(50, 0, 50, 1);
                DateTime tickAt = DateTime.Now;
                low.TickNotes(tickAt.AddSeconds(5));
                high.TickNotes(tickAt.AddSeconds(5));
                ok &= Check(lines, Loc.T("РѕРґРёРЅР°РєРѕРІР°СЏ СЃРєРѕСЂРѕСЃС‚СЊ РЅРѕС‚РѕРє", "same note rate"),
                            Math.Abs(low.GetGen(50, 50).Notes - high.GetGen(50, 50).Notes) < 0.001);
                ok &= Check(lines, Loc.T("С†РµРЅР° РЅРѕС‚РєРё РІС‹С€Рµ", "higher note value"),
                            high.PendingDollars(high.GetGen(50, 50)) > low.PendingDollars(low.GetGen(50, 50)));
                ok &= Check(lines, Loc.T("Р·Р°Р±РѕСЂ РіРµРЅРµСЂР°С‚РѕСЂР°", "take generator back"),
                            low.TakeToInventory(50, 50) && low.InvCount(0) == 1 && low.Gens.Count == 0);

                m.AddXp(1000);
                ok &= Check(lines, Loc.T("СѓСЂРѕРІРµРЅСЊ", "level up"), m.Level > 1);
                m.Money = 1e9;
                ok &= Check(lines, Loc.T("РЅРµС‚ Р±Р»РѕРєРёСЂРѕРІРєРё РїРѕ СѓСЂРѕРІРЅСЋ", "no level lock"), m.Buy(7, 1) && m.InvCount(7) == 1);
                ok &= Check(lines, Loc.T("20+ РіРµРЅРµСЂР°С‚РѕСЂРѕРІ", "20+ generators"), GenTypes.Items.Length >= 20);

                GameModel up = new GameModel();
                up.LevelPoints = 5;
                up.Prestige = 3;
                ok &= Check(lines, "note rate upgrade",
                            up.BuyLevelUpgrade(0) && Math.Abs(up.CurrentNoteRate() - 1.5) < 0.001 && up.LevelPoints == 4);
                ok &= Check(lines, Loc.T("РїСЂРѕРєР°С‡РєР° РѕРїС‹С‚Р°", "xp upgrade"),
                            up.BuyLevelUpgrade(1) && Math.Abs(up.XpBonus - 0.5) < 0.001);
                ok &= Check(lines, "prestige note rate upgrade",
                            up.BuyPrestigeUpgrade(0) && Math.Abs(up.CurrentNoteRate() - 3.5) < 0.001 && up.Prestige == 2);
                up.Sound = false;
                up.CameraTheta = 33;
                up.CameraPhi = 71;
                up.CameraRadius = 13;
                GameModel up2 = Deserialize(up.Serialize());
                ok &= Check(lines, Loc.T("РїСЂРѕРєР°С‡РєР° СЃРѕС…СЂР°РЅСЏРµС‚СЃСЏ", "upgrades persist"),
                            up2.LevelPoints == up.LevelPoints && up2.LevelUpg[0] == 1 && up2.PrestigeUpg[0] == 1 &&
                            Math.Abs(up2.NoteRateBonus - 3.0) < 0.001 &&
                            Math.Abs(up2.XpBonus - 0.5) < 0.001 && up2.Prestige == 2);
                ok &= Check(lines, Loc.T("РЅР°СЃС‚СЂРѕР№РєРё СЃРѕС…СЂР°РЅСЏСЋС‚СЃСЏ", "settings persist"),
                            !up2.Sound && Math.Abs(up2.CameraTheta - 33) < 0.001 &&
                            Math.Abs(up2.CameraPhi - 71) < 0.001 && Math.Abs(up2.CameraRadius - 13) < 0.001);

                GameModel cap = new GameModel();
                cap.Inventory[0] = 200;
                int limit = cap.MaxGens();
                for (int k = 0; k < limit; k++) cap.Place(k % Size, 0, k / Size, 0);
                ok &= Check(lines, Loc.T("Р»РёРјРёС‚ РіРµРЅРµСЂР°С‚РѕСЂРѕРІ", "generator limit"),
                            cap.PlacedCount() == limit && !cap.Place(50, 0, 20, 0));

                string saved = m.Serialize();
                GameModel m2 = Deserialize(saved);
                ok &= Check(lines, Loc.T("СЃРѕС…СЂР°РЅРµРЅРёРµ/Р·Р°РіСЂСѓР·РєР°", "save/load"), m2.Level == m.Level && m2.Gens.Count == m.Gens.Count);
                GameModel oldSave = Deserialize("v=5\ng=50,0,50,1,80\n");
                ok &= Check(lines, Loc.T("СЃС‚Р°СЂРѕРµ СЃРѕС…СЂР°РЅРµРЅРёРµ РІ РЅРѕС‚РєРё", "old save converted to notes"),
                            Math.Abs(oldSave.GetGen(50, 50).Notes - 80.0 / GenTypes.Items[1].Income) < 0.01);

                GameModel boost = new GameModel();
                boost.Money = 1000;
                boost.Buy(0, 1);
                boost.Place(50, 0, 50, 0);
                double baseRate = boost.TotalIncome();
                boost.Mult = 2.0;
                ok &= Check(lines, Loc.T("РјРЅРѕР¶РёС‚РµР»СЊ РІР»РёСЏРµС‚ РЅР° РґРѕС…РѕРґ", "multiplier affects income") +
                                   Loc.T(" Рё СЃР»РѕР¶РЅРµРµ СЃ РєРѕР»РёС‡РµСЃС‚РІРѕРј", " and harder with amount"),
                            boost.TotalIncome() > baseRate &&
                            boost.NoteBoostChance() < 0.01 && boost.NoteBoostGain() < 0.01);
                Gen3D baseG = new Gen3D(); baseG.Type = 0;
                double baseShop = boost.BaseNoteValue(baseG);
                ok &= Check(lines, "Shop base value ignores multiplier",
                            Math.Abs(baseShop - GenTypes.Items[0].Income) < 0.001 &&
                            Math.Abs(boost.BaseNoteValue(0) - baseShop) < 0.001 &&
                            boost.NoteValueInt(baseG) > baseShop);
                ok &= Check(lines, "Boost chance scales with stack",
                            boost.NoteBoostChance(1) > 0 &&
                            boost.NoteBoostChance(5) > boost.NoteBoostChance(1) &&
                            Math.Abs(boost.NoteBoostChance(5) - boost.NoteBoostChance() * 5) < 0.001);
                GameModel noTickBoost = new GameModel();
                noTickBoost.BoostChanceBonus = 10;
                Gen3D tickG = new Gen3D(); tickG.Type = 0; tickG.X = 51; tickG.Z = 51;
                noTickBoost.Gens[GameModel.Key(51, 0, 51)] = tickG;
                noTickBoost.TickNotes(DateTime.Now.AddSeconds(1));
                ok &= Check(lines, "No boost while notes accumulate",
                            Math.Abs(noTickBoost.Mult - 1.0) < 0.001 && tickG.Notes > 0);
                GameModel collectBoost = new GameModel();
                collectBoost.BoostChanceBonus = 10;
                Gen3D collectG = new Gen3D(); collectG.Type = 0; collectG.X = 52; collectG.Z = 52;
                collectG.Notes = 20;
                collectBoost.Gens[GameModel.Key(52, 0, 52)] = collectG;
                collectBoost.Collect(52, 52);
                ok &= Check(lines, "Boost rolled on collection", collectBoost.Mult > 1.0);
                boost.Mult = 1000;
                ok &= Check(lines, Loc.T("РЅРµС‚ РїРѕС‚РѕР»РєР° РјРЅРѕР¶РёС‚РµР»СЏ", "no multiplier cap"),
                            Deserialize(boost.Serialize()).Mult > 900);
                boost.Mult = 2.0;
                GameModel boostedSave = Deserialize(boost.Serialize());
                ok &= Check(lines, Loc.T("РјРЅРѕР¶РёС‚РµР»СЊ СЃРѕС…СЂР°РЅСЏРµС‚СЃСЏ", "multiplier persists"), boostedSave.Mult > 1.9);

                int before = m2.PrestigeCount;
                m2.Money = 10;
                m2.Level = 1;
                ok &= Check(lines, Loc.T("РїСЂРµСЃС‚РёР¶ Р·Р°Р±Р»РѕРєРёСЂРѕРІР°РЅ", "prestige locked"), m2.DoPrestige() == 0 && m2.PrestigeCount == before);
                m2.Money = PrestigePrice;
                m2.Level = PrestigeLevel;
                m2.DoPrestige();
                ok &= Check(lines, Loc.T("РїСЂРµСЃС‚РёР¶", "prestige"), m2.PrestigeCount > before && m2.Gens.Count == 0 && m2.Level == 1);
                m2.Money = 1e9;
                m2.LevelPoints = 7;
                m2.TestReset();
                ok &= Check(lines, Loc.T("С‚РµСЃС‚РѕРІС‹Р№ СЃР±СЂРѕСЃ", "test reset"),
                            m2.Money == 100 && m2.Level == 1 && m2.LevelPoints == 0 && m2.Gens.Count == 0 && m2.Mult == 1.0);
            }
            catch (Exception ex)
            {
                lines.Add("FAIL " + Loc.T("РёСЃРєР»СЋС‡РµРЅРёРµ: ", "exception: ") + ex);
                ok = false;
            }
            return ok;
        }

        private static bool Check(List<string> lines, string name, bool condition)
        {
            lines.Add((condition ? "OK   " : "FAIL ") + name);
            return condition;
        }
    }
}

