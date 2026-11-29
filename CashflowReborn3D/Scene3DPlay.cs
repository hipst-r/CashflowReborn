using System;
using System.Collections.Generic;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Media.Media3D;

namespace CashflowReborn3D
{
    public partial class Scene3D
    {
        public void SetPlayer(double x, double z, double y, double angleDegrees, double speed = 0, double timeSeconds = 0)
        {
            target = new Point3D(x, 1.1 + y, z);
            if (playerTransform == null)
            {
                playerAxis = new AxisAngleRotation3D(new Vector3D(0, 1, 0), angleDegrees);
                playerTranslate = new TranslateTransform3D(x, y, z);
                playerTransform = new Transform3DGroup();
                playerTransform.Children.Add(new RotateTransform3D(playerAxis));
                playerTransform.Children.Add(playerTranslate);
                playerVisual.Transform = playerTransform;
            }
            playerAxis.Angle = angleDegrees;
            playerTranslate.OffsetX = x;
            playerTranslate.OffsetY = y;
            playerTranslate.OffsetZ = z;

            if (leftLegVisual != null && leftLegAxis != null)
            {
                double amount = Math.Min(1.0, speed / 5.6);
                double swing = Math.Sin(timeSeconds * 11.0) * 30.0 * amount;
                leftLegAxis.Angle = swing;
                rightLegAxis.Angle = -swing;
                leftArmAxis.Angle = -swing * 0.7;
                rightArmAxis.Angle = swing * 0.7;
            }

            UpdateCamera();
        }

        public void RefreshGens(GameModel model)
        {
            if (model == null || model.Revision == lastRevision) return;
            lastRevision = model.Revision;
            genLayer.Children.Clear();
            modelToCell.Clear();
            noteTextCache.Clear();
            noteRenderAt.Clear();
            noteHosts.Clear();
            genBlocks.Clear();
            effectTypes.Clear();
            sparks.Clear();
            bursts.Clear();
            effectLayer.Children.Clear();

            foreach (Gen3D g in model.Gens.Values)
            {
                string cell = GameModel.Key(g.X, 0, g.Z);
                Point3D c = new Point3D(g.X + 0.5, 0.5, g.Z + 0.5);
                GenType t = GenTypes.Items[g.Type];

                Color blockColor = g.Type >= 6 && g.Type < GenTypes.GlowByType.Length
                                   ? GenTypes.GlowByType[g.Type] : t.Color;
                GeometryModel3D block = AddBox(genLayer, c, new Vector3D(0.96, 0.96, 0.96), Solid(blockColor, 105));
                modelToCell[block] = cell;
                genBlocks[cell] = block;
                // A smaller green parallelepiped with a dark marking texture
                // on its upward face. It stays a real 3D model on the box.
                string noteText = NoteText(model, g);
                ModelVisual3D note = new ModelVisual3D();
                note.Content = BuildNoteModel(noteText);
                note.Transform = new TranslateTransform3D(g.X + 0.5, 0, g.Z + 0.5);
                genLayer.Children.Add(note);
                noteHosts[cell] = note;
                noteTextCache[cell] = noteText;
                noteRenderAt[cell] = DateTime.Now;

                // Generators below Andromeda are deliberately static: no
                // shimmer, no glow animation, no particles at all.
                if (g.Type >= 6)
                {
                    effectTypes[cell] = g.Type;
                    MeshGeometry3D shape = ShapeMesh(ShapeForType(g.Type));
                    for (int p = 0; p < 2; p++)
                    {
                        DiffuseMaterial spriteMat = SpriteMaterial(SpriteForType(g.Type), 0.0);
                        ModelVisual3D host = new ModelVisual3D();
                        GeometryModel3D mesh = new GeometryModel3D(shape, spriteMat);
                        host.Content = mesh;
                        effectLayer.Children.Add(host);
                        Spark s = new Spark
                        {
                            Visual = host,
                            Brush = spriteMat.Brush,
                            BaseX = g.X,
                            BaseZ = g.Z,
                            Type = g.Type
                        };
                        ResetSpark(s, true);
                        sparks.Add(s);
                    }
                }
            }
        }

        private static string NoteText(GameModel model, Gen3D g)
        {
            double noteVal = Math.Max(1, Math.Floor(model.NoteValue(g)));
            // Top line: value of one note. Bottom line: how many whole notes
            // are waiting (not their dollar value), so the flow stays obvious.
            return GameModel.FmtInt(noteVal) + " " + Loc.DollarWord + "\n" + GameModel.FmtInt(Math.Floor(g.Notes));
        }

        private static string[] Glyph(char c)
        {
            switch (char.ToLowerInvariant(c))
            {
                case '0': return new string[] { "01110", "10001", "10011", "10101", "11001", "10001", "01110" };
                case '1': return new string[] { "00100", "01100", "00100", "00100", "00100", "00100", "01110" };
                case '2': return new string[] { "01110", "10001", "00001", "00010", "00100", "01000", "11111" };
                case '3': return new string[] { "11110", "00001", "00001", "01110", "00001", "00001", "11110" };
                case '4': return new string[] { "00010", "00110", "01010", "10010", "11111", "00010", "00010" };
                case '5': return new string[] { "11111", "10000", "11110", "00001", "00001", "10001", "01110" };
                case '6': return new string[] { "00110", "01000", "10000", "11110", "10001", "10001", "01110" };
                case '7': return new string[] { "11111", "00001", "00010", "00100", "01000", "01000", "01000" };
                case '8': return new string[] { "01110", "10001", "10001", "01110", "10001", "10001", "01110" };
                case '9': return new string[] { "01110", "10001", "10001", "01111", "00001", "00010", "01100" };
                case '$': return new string[] { "00100", "01111", "10100", "01110", "00101", "11110", "00100" };
                case '.': return new string[] { "00000", "00000", "00000", "00000", "00000", "01100", "01100" };
                case 'k': return new string[] { "10001", "10010", "10100", "11000", "10100", "10010", "10001" };
                case 'm': return new string[] { "10001", "11011", "10101", "10101", "10001", "10001", "10001" };
                case 'b': return new string[] { "11110", "10001", "10001", "11110", "10001", "10001", "11110" };
                case 't': return new string[] { "11111", "00100", "00100", "00100", "00100", "00100", "00100" };
                case 'd': return new string[] { "00001", "00001", "01101", "10011", "10001", "10001", "01111" };
                case 'o': return new string[] { "00000", "01110", "10001", "10001", "10001", "10001", "01110" };
                case 'l': return new string[] { "01100", "00100", "00100", "00100", "00100", "00100", "01110" };
                case 'a': return new string[] { "00000", "01110", "00001", "01111", "10001", "10001", "01111" };
                case 'r': return new string[] { "00000", "01010", "01100", "01000", "01000", "01000", "01000" };
                case 'д': return new string[] { "00001", "00001", "01101", "10011", "10001", "10001", "01111" };
                case 'о': return new string[] { "00000", "01110", "10001", "10001", "10001", "10001", "01110" };
                case 'л': return new string[] { "10000", "10000", "10000", "10000", "10000", "10000", "11111" };
                case 'р': return new string[] { "00000", "01110", "10001", "10001", "01110", "10000", "10000" };
                default: return new string[] { "00000", "00000", "00000", "00000", "00000", "00000", "00000" };
            }
        }

        // The marking is baked from opaque cubes lying on the note's top face.
        // Text is mirrored and turned 90 degrees, then translated to its
        // generator. It never rotates with the camera.
        private Model3D BuildNoteModel(string text)
        {
            Model3D cached;
            if (noteModelCache.TryGetValue(text, out cached)) return cached;

            StaticBatch batch = new StaticBatch();

            batch.AddBox(new Point3D(0, 1.04, 0), new Vector3D(0.42, 0.12, 0.58),
                         Color.FromRgb(80, 230, 105), 55);

            string[] lines = text.Split('\n');
            for (int li = 0; li < lines.Length && li < 2; li++)
            {
                string line = lines[li];
                if (string.IsNullOrEmpty(line)) continue;
                double cw = Math.Min(0.008, 0.32 / (line.Length * 5.4));
                double ch = cw * 1.55;
                double advance = cw * 5.4;
                double total = line.Length * advance - cw * 0.4;
                // First line centred; the amount sits at the bottom-right corner.
                double startX = li == 0 ? -total / 2.0 + cw / 2.0
                                        : 0.15 - total + cw / 2.0;
                double baseZ = li == 0 ? -0.085 : 0.085;

                for (int ci = 0; ci < line.Length; ci++)
                {
                    string[] glyph = Glyph(line[ci]);
                    for (int row = 0; row < 7; row++)
                    {
                        string bits = glyph[row];
                        for (int col = 0; col < 5; col++)
                        {
                            if (bits[col] != '1') continue;
                            double u = startX + ci * advance + col * cw;
                            double v = baseZ + (3 - row) * ch;
                            // Mirror horizontally (u -> -u), then turn 90 degrees.
                            // Mapping (u,v) -> (v,u) keeps the reflection; (v,-u)
                            // would be a pure rotation with no mirror at all.
                            double px = v;
                            double pz = u;
                            batch.AddBox(new Point3D(px, 1.108, pz),
                                         new Vector3D(ch * 0.95, 0.012, cw * 0.95),
                                         Color.FromRgb(8, 42, 18), 0);
                        }
                    }
                }
            }

            Model3DGroup group = new Model3DGroup();
            batch.Flush(group);
            group.Freeze();
            if (noteModelCache.Count > 512) noteModelCache.Clear();
            noteModelCache[text] = group;
            return group;
        }

        public void UpdateNotes(GameModel model)
        {
            if (model == null) return;
            foreach (Gen3D g in model.Gens.Values)
            {
                string cell = GameModel.Key(g.X, 0, g.Z);
                ModelVisual3D host;
                if (!noteHosts.TryGetValue(cell, out host)) continue;

                string text = NoteText(model, g);
                string old;
                DateTime rendered;
                bool changed = !noteTextCache.TryGetValue(cell, out old) || old != text;
                bool due = !noteRenderAt.TryGetValue(cell, out rendered) ||
                           DateTime.Now.Subtract(rendered).TotalSeconds >= 0.2;
                if (changed && due)
                {
                    // The slab + digits are cached by their exact text, so
                    // twenty generators showing the same amount share one
                    // frozen Model3D instead of rebuilding thousands of boxes.
                    host.Content = BuildNoteModel(text);
                    noteTextCache[cell] = text;
                    noteRenderAt[cell] = DateTime.Now;
                }
            }
        }

        private static int SpriteForType(int type)
        {
            if (type < 0 || type >= GenTypes.SpriteByType.Length) return 0;
            return GenTypes.SpriteByType[type];
        }

        private static int ShapeForType(int type)
        {
            if (type < 0 || type >= GenTypes.ShapeByType.Length) return 0;
            return GenTypes.ShapeByType[type];
        }

        private static double ParticleScale(int type)
        {
            if (type < 0 || type >= GenTypes.ParticleScaleByType.Length) return 1.0;
            return GenTypes.ParticleScaleByType[type];
        }

        private static double ParticleSpin(int type)
        {
            if (type < 0 || type >= GenTypes.ParticleSpinByType.Length) return 9.0;
            return GenTypes.ParticleSpinByType[type];
        }

        private static double ParticleDrift(int type)
        {
            if (type < 0 || type >= GenTypes.ParticleDriftByType.Length) return 1.0;
            return GenTypes.ParticleDriftByType[type];
        }

        private BitmapImage SpriteImage(int sprite)
        {
            BitmapImage image;
            if (spriteImages.TryGetValue(sprite, out image)) return image;

            string[] names = new string[]
            {
                "andromeda", "singularity", "spectrum", "aurora", "phase", "prism",
                "comet", "nebula", "void", "time", "dream", "infinity",
                "eternity", "omega", "quantum", "cosmos", "paradox", "ultimate"
            };
            int index = Math.Max(0, Math.Min(names.Length - 1, sprite));
            string file = System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory,
                                                 "textures", names[index] + ".png");
            if (System.IO.File.Exists(file))
            {
                image = new BitmapImage();
                image.BeginInit();
                image.UriSource = new Uri(file, UriKind.Absolute);
                image.CacheOption = BitmapCacheOption.OnLoad;
                image.EndInit();
            }
            else
            {
                image = null;
            }
            spriteImages[sprite] = image;
            return image;
        }

        // Each particle owns its brush so opacity can fade independently.
        private DiffuseMaterial SpriteMaterial(int sprite, double opacity)
        {
            BitmapImage image = SpriteImage(sprite);
            Brush brush;
            if (image != null)
            {
                ImageBrush ib = new ImageBrush(image);
                ib.Stretch = Stretch.Fill;
                ib.TileMode = TileMode.None;
                brush = ib;
            }
            else
            {
                brush = new SolidColorBrush(Color.FromRgb(210, 230, 190));
            }
            brush.Opacity = Math.Max(0.0, Math.Min(1.0, opacity));
            return new DiffuseMaterial(brush);
        }

        private static double[] ShapePoints(int shape)
        {
            List<double> p = new List<double>();
            int i;
            double a, r;
            switch (shape)
            {
                case 0: // circle
                    for (i = 0; i < 16; i++)
                    {
                        a = i * Math.PI * 2.0 / 16.0;
                        p.Add(Math.Cos(a)); p.Add(Math.Sin(a));
                    }
                    break;
                case 1: // leaf
                    p.AddRange(new double[] { 0, 1, 0.55, 0.45, 0.78, 0, 0.55, -0.45,
                                              0, -1, -0.55, -0.45, -0.78, 0, -0.55, 0.45 });
                    break;
                case 2: // star
                    for (i = 0; i < 10; i++)
                    {
                        a = (-90 + i * 36) * Math.PI / 180.0;
                        r = i % 2 == 0 ? 1.0 : 0.42;
                        p.Add(Math.Cos(a) * r); p.Add(Math.Sin(a) * r);
                    }
                    break;
                case 3: // diamond
                    p.AddRange(new double[] { 0, 1, 0.72, 0, 0, -1, -0.72, 0 });
                    break;
                case 4: // comet / flame
                    p.AddRange(new double[] { 0, 1, 0.52, 0.38, 0.45, -0.32,
                                              0, -1, -0.45, -0.32, -0.52, 0.38 });
                    break;
                case 5: // cloud puff
                    for (i = 0; i < 14; i++)
                    {
                        a = i * Math.PI * 2.0 / 14.0;
                        r = 0.72 + 0.16 * Math.Cos(a * 3) + 0.08 * Math.Sin(a * 5);
                        p.Add(Math.Cos(a) * r); p.Add(Math.Sin(a) * r);
                    }
                    break;
                case 6: // hourglass
                    p.AddRange(new double[] { 0, 1, 0.58, 0.52, 0.14, 0, 0.58, -0.52,
                                              0, -1, -0.58, -0.52, -0.14, 0, -0.58, 0.52 });
                    break;
                default: // hex
                    for (i = 0; i < 6; i++)
                    {
                        a = i * Math.PI * 2.0 / 6.0;
                        p.Add(Math.Cos(a)); p.Add(Math.Sin(a));
                    }
                    break;
            }
            return p.ToArray();
        }

        private MeshGeometry3D ShapeMesh(int shape)
        {
            MeshGeometry3D cached;
            if (spriteMeshes.TryGetValue(shape, out cached)) return cached;

            double[] pts = ShapePoints(shape);
            double radius = 0.15;
            MeshGeometry3D mesh = new MeshGeometry3D();
            mesh.Positions.Add(new Point3D(0, 0, 0));
            mesh.Normals.Add(new Vector3D(0, 0, 1));
            mesh.TextureCoordinates.Add(new Point(0.5, 0.5));

            for (int i = 0; i < pts.Length; i += 2)
            {
                double nx = pts[i];
                double ny = pts[i + 1];
                mesh.Positions.Add(new Point3D(nx * radius, ny * radius, 0));
                mesh.Normals.Add(new Vector3D(0, 0, 1));
                mesh.TextureCoordinates.Add(new Point(0.5 + nx * 0.5, 0.5 - ny * 0.5));
            }

            int n = pts.Length / 2;
            for (int i = 1; i <= n; i++)
            {
                mesh.TriangleIndices.Add(0);
                mesh.TriangleIndices.Add(i);
                mesh.TriangleIndices.Add(i == n ? 1 : i + 1);
            }

            mesh.Freeze();
            spriteMeshes[shape] = mesh;
            return mesh;
        }

        private static Color Lighten(Color c, double k)
        {
            k = Math.Max(0, Math.Min(1, k));
            return Color.FromRgb(
                (byte)Math.Min(255, c.R + (255 - c.R) * k),
                (byte)Math.Min(255, c.G + (255 - c.G) * k),
                (byte)Math.Min(255, c.B + (255 - c.B) * k));
        }

        private static Color MixColor(Color a, Color b, double k)
        {
            k = Math.Max(0, Math.Min(1, k));
            return Color.FromRgb(
                (byte)(a.R + (b.R - a.R) * k),
                (byte)(a.G + (b.G - a.G) * k),
                (byte)(a.B + (b.B - a.B) * k));
        }

        private static Color ShiftChannels(Color c)
        {
            return Color.FromRgb(c.G, c.B, c.R);
        }

        // Themed shimmer. Only types >= 6 ever reach this method; the first six
        // generators keep their plain cube colour forever. Each animated type
        // blends its own two colours, with a different waveform and speed.
        private static Color ShimmerColor(int type, double t)
        {
            if (type < 0 || type >= GenTypes.ShimmerPaletteA.Length) return Colors.White;

            // Spectrum keeps its full rainbow; every other type has its own pair.
            if (type == 8) return GenTypes.Gradient(type, t * 2.2);

            Color a = GenTypes.ShimmerPaletteA[type];
            Color b = GenTypes.ShimmerPaletteB[type];
            int style = type < GenTypes.ShimmerStyleByType.Length
                        ? GenTypes.ShimmerStyleByType[type] : 0;
            double speed = 0.85 + (type % 6) * 0.17;
            double p = t * speed + type * 0.41;
            double wave;

            switch (style)
            {
                case 0:
                    wave = 0.5 + 0.5 * Math.Sin(p * 1.3);
                    break;
                case 1:
                    {
                        double v = 0.5 + 0.5 * Math.Sin(p * 4.1);
                        wave = v * v * v;
                        break;
                    }
                case 2:
                    wave = 0.5 + 0.5 * Math.Sin(p * 2.3);
                    break;
                case 3:
                    {
                        int step = ((int)Math.Floor(p * 3.2)) % 3;
                        wave = step == 0 ? 0.92 : step == 1 ? 0.35 : 0.62;
                        break;
                    }
                case 4:
                    wave = 0.15 + 0.70 * (0.5 + 0.5 * Math.Sin(p * 1.9));
                    break;
                case 5:
                    wave = 0.5 + 0.35 * Math.Sin(p * 1.7);
                    break;
                default:
                    wave = 0.5 + 0.5 * Math.Sin(p * 2.0);
                    break;
            }
            return MixColor(a, b, wave);
        }

        private void PlaceAroundCube(double baseX, double baseZ, out double x, out double y, out double z)
        {
            double jx = (burstRnd.NextDouble() - 0.5) * 0.62;
            double jz = (burstRnd.NextDouble() - 0.5) * 0.62;
            double h = 0.20 + burstRnd.NextDouble() * 0.78;
            switch (burstRnd.Next(5))
            {
                case 0: // top
                    x = baseX + 0.5 + jx;
                    z = baseZ + 0.5 + jz;
                    y = 1.12 + burstRnd.NextDouble() * 0.08;
                    break;
                case 1: // front
                    x = baseX + 0.5 + jx;
                    z = baseZ + 0.04;
                    y = h;
                    break;
                case 2: // back
                    x = baseX + 0.5 + jx;
                    z = baseZ + 0.96;
                    y = h;
                    break;
                case 3: // left
                    x = baseX + 0.04;
                    z = baseZ + 0.5 + jz;
                    y = h;
                    break;
                default: // right
                    x = baseX + 0.96;
                    z = baseZ + 0.5 + jz;
                    y = h;
                    break;
            }
        }

        private void SetDrift(double baseX, double baseZ, double x, double z, bool burst, int type,
                              out double vx, out double vy, out double vz)
        {
            double dx = x - (baseX + 0.5);
            double dz = z - (baseZ + 0.5);
            double len = Math.Sqrt(dx * dx + dz * dz);
            if (len < 0.001)
            {
                dx = burstRnd.NextDouble() - 0.5;
                dz = burstRnd.NextDouble() - 0.5;
                len = Math.Sqrt(dx * dx + dz * dz);
                if (len < 0.001) { dx = 1.0; dz = 0.0; len = 1.0; }
            }
            double speed = burst ? 0.16 + burstRnd.NextDouble() * 0.10
                                 : 0.10 + burstRnd.NextDouble() * 0.08;
            speed *= ParticleDrift(type);
            vx = dx / len * speed;
            vz = dz / len * speed;
            vy = 0.03 + burstRnd.NextDouble() * 0.05;
        }

        private void ResetSpark(Spark s, bool initial)
        {
            PlaceAroundCube(s.BaseX, s.BaseZ, out s.X, out s.Y, out s.Z);
            SetDrift(s.BaseX, s.BaseZ, s.X, s.Z, false, s.Type, out s.VX, out s.VY, out s.VZ);
            s.MaxLife = 1.6 + burstRnd.NextDouble() * 1.0;
            s.Life = initial ? s.MaxLife * (0.15 + burstRnd.NextDouble() * 0.85) : s.MaxLife;
            s.Spin = burstRnd.NextDouble() * 360.0;
        }

        private static double OpacityEnvelope(double life, double maxLife)
        {
            if (life <= 0 || maxLife <= 0) return 0;
            double age = maxLife - life;
            double appear = Math.Min(1.0, age / (maxLife * 0.22));
            double vanish = Math.Min(1.0, life / (maxLife * 0.38));
            return Math.Max(0.0, Math.Min(appear, vanish));
        }

        private Transform3D BillboardTransform(double x, double y, double z, double spin, double scale)
        {
            // Build the quad basis directly from the camera, identical to
            // transform.rotation = Camera.main.transform.rotation in Unity.
            Vector3D f = camera.LookDirection;
            f.Normalize();
            Vector3D up = camera.UpDirection;
            up.Normalize();
            Vector3D right = Vector3D.CrossProduct(f, up);
            if (right.Length < 0.0001) right = new Vector3D(1, 0, 0);
            right.Normalize();
            up = Vector3D.CrossProduct(right, f);
            up.Normalize();

            double a = spin * Math.PI / 180.0;
            double cs = Math.Cos(a);
            double sn = Math.Sin(a);
            Vector3D ax = (right * cs + up * sn) * scale;
            Vector3D ay = (up * cs - right * sn) * scale;
            Vector3D az = -f; // mesh normal +Z points straight at the camera

            // Nudge the quad toward the camera so it never intersects the cube.
            const double cameraOffset = 0.18;
            Matrix3D m = Matrix3D.Identity;
            m.M11 = ax.X; m.M21 = ax.Y; m.M31 = ax.Z;
            m.M12 = ay.X; m.M22 = ay.Y; m.M32 = ay.Z;
            m.M13 = az.X; m.M23 = az.Y; m.M33 = az.Z;
            m.M14 = x + az.X * cameraOffset;
            m.M24 = y + az.Y * cameraOffset;
            m.M34 = z + az.Z * cameraOffset;
            return new MatrixTransform3D(m);
        }

        public void UpdateGenEffects(double timeSeconds, double dt)
        {
            if (sparks != null && dt > 0)
            {
                foreach (Spark s in sparks)
                {
                    s.Life -= dt;
                    if (s.Life <= 0) ResetSpark(s, false);
                    s.X += s.VX * dt;
                    s.Y += s.VY * dt;
                    s.Z += s.VZ * dt;
                    s.Brush.Opacity = OpacityEnvelope(s.Life, s.MaxLife);
                    s.Spin += ParticleSpin(s.Type) * dt;
                    s.Visual.Transform = BillboardTransform(s.X, s.Y, s.Z, s.Spin, ParticleScale(s.Type));
                }
            }

            if (timeSeconds - lastSparkColorAt < 0.08) return;
            lastSparkColorAt = timeSeconds;

            // One material update per animated generator, not per particle.
            foreach (KeyValuePair<string, int> kv in effectTypes)
            {
                GeometryModel3D block;
                if (genBlocks.TryGetValue(kv.Key, out block))
                {
                    Material bm = Solid(ShimmerColor(kv.Value, timeSeconds), 95);
                    block.Material = bm;
                    block.BackMaterial = bm;
                }
            }
        }

        public void SpawnBurst(double x, double z, int type)
        {
            if (type < 6 || effectLayer == null || bursts == null) return;
            MeshGeometry3D shape = ShapeMesh(ShapeForType(type));
            for (int i = 0; i < 3; i++)
            {
                DiffuseMaterial spriteMat = SpriteMaterial(SpriteForType(type), 0.0);
                ModelVisual3D host = new ModelVisual3D();
                GeometryModel3D mesh = new GeometryModel3D(shape, spriteMat);
                host.Content = mesh;
                effectLayer.Children.Add(host);
                double life = 0.7 + burstRnd.NextDouble() * 0.35;
                BurstParticle p = new BurstParticle
                {
                    Visual = host,
                    Brush = spriteMat.Brush,
                    Type = type,
                    Life = life,
                    MaxLife = life,
                    Spin = burstRnd.NextDouble() * 360.0
                };
                PlaceAroundCube(x, z, out p.X, out p.Y, out p.Z);
                SetDrift(x, z, p.X, p.Z, true, type, out p.VX, out p.VY, out p.VZ);
                bursts.Add(p);
            }
        }

        public void UpdateBursts(double dt)
        {
            if (bursts == null || bursts.Count == 0 || dt <= 0) return;
            for (int i = bursts.Count - 1; i >= 0; i--)
            {
                BurstParticle p = bursts[i];
                p.Life -= dt;
                if (p.Life <= 0)
                {
                    effectLayer.Children.Remove(p.Visual);
                    bursts.RemoveAt(i);
                    continue;
                }
                p.X += p.VX * dt;
                p.Y += p.VY * dt;
                p.Z += p.VZ * dt;
                p.Brush.Opacity = OpacityEnvelope(p.Life, p.MaxLife);
                p.Spin += ParticleSpin(p.Type) * dt;
                p.Visual.Transform = BillboardTransform(p.X, p.Y, p.Z, p.Spin, ParticleScale(p.Type));
            }
        }

        private void BuildPlacementPreview()
        {
            placementPreview = new ModelVisual3D();
            Material mat = Solid(Color.FromRgb(120, 255, 140), 120);
            AddBox(placementPreview, new Point3D(0, 0.07, 0), new Vector3D(0.92, 0.12, 0.92), mat);
            SolidColorBrush glowBrush = new SolidColorBrush(Color.FromRgb(230, 255, 210));
            glowBrush.Freeze();
            EmissiveMaterial glow = new EmissiveMaterial(glowBrush);
            glow.Freeze();
            AddBox(placementPreview, new Point3D(0, 0.15, 0), new Vector3D(0.62, 0.08, 0.62), glow);
        }

        public void ShowPlacement(int x, int z)
        {
            if (placementPreview == null) return;
            if (!world.Children.Contains(placementPreview)) world.Children.Add(placementPreview);
            // The generator cube is centred on the tile with AddBox(x + 0.5, ...).
            // Use the same origin here, otherwise the preview drifts across tile lines.
            placementPreview.Transform = new TranslateTransform3D(x + 0.5, 0, z + 0.5);
        }

        public void HidePlacement()
        {
            if (placementPreview == null) return;
            if (world.Children.Contains(placementPreview)) world.Children.Remove(placementPreview);
        }


        public bool TryPickPlacement(Point point, out int tx, out int tz)
        {
            tx = -1;
            tz = -1;
            if (viewport == null) return false;

            GeometryModel3D hitModel = null;
            MeshGeometry3D hitMesh = null;
            Point3D hitPoint = new Point3D();
            int i1 = 0, i2 = 0, i3 = 0;
            double bestDistance = double.MaxValue;

            VisualTreeHelper.HitTest(
                viewport,
                null,
                delegate(HitTestResult result)
                {
                    RayMeshGeometry3DHitTestResult mr = result as RayMeshGeometry3DHitTestResult;
                    if (mr == null) return HitTestResultBehavior.Continue;
                    GeometryModel3D gm = mr.ModelHit as GeometryModel3D;
                    if (gm == null || !modelToCell.ContainsKey(gm)) return HitTestResultBehavior.Continue;
                    if (mr.DistanceToRayOrigin >= bestDistance) return HitTestResultBehavior.Continue;
                    bestDistance = mr.DistanceToRayOrigin;
                    hitModel = gm;
                    hitMesh = mr.MeshHit;
                    hitPoint = mr.PointHit;
                    i1 = mr.VertexIndex1;
                    i2 = mr.VertexIndex2;
                    i3 = mr.VertexIndex3;
                    return HitTestResultBehavior.Continue;
                },
                new PointHitTestParameters(point));

            if (hitModel != null && hitMesh != null &&
                i1 >= 0 && i2 >= 0 && i3 >= 0 &&
                i1 < hitMesh.Positions.Count && i2 < hitMesh.Positions.Count && i3 < hitMesh.Positions.Count)
            {
                Transform3D tr = hitModel.Transform;
                Point3D v1 = tr == null ? hitMesh.Positions[i1] : tr.Transform(hitMesh.Positions[i1]);
                Point3D v2 = tr == null ? hitMesh.Positions[i2] : tr.Transform(hitMesh.Positions[i2]);
                Point3D v3 = tr == null ? hitMesh.Positions[i3] : tr.Transform(hitMesh.Positions[i3]);

                Vector3D normal = Vector3D.CrossProduct(v2 - v1, v3 - v1);
                if (normal.LengthSquared < 1e-12) return false;
                normal.Normalize();

                string cell;
                if (!modelToCell.TryGetValue(hitModel, out cell)) return false;
                string[] parts = cell.Split(',');
                int gx = int.Parse(parts[0], CultureInfo.InvariantCulture);
                int gz = int.Parse(parts[2], CultureInfo.InvariantCulture);

                // Point the normal out of the cube regardless of triangle winding.
                Vector3D outward = hitPoint - new Point3D(gx + 0.5, 0.5, gz + 0.5);
                if (Vector3D.DotProduct(normal, outward) < 0) normal = -normal;

                int stepX = 0, stepZ = 0;
                if (Math.Abs(normal.X) >= Math.Abs(normal.Z) && Math.Abs(normal.Y) < Math.Abs(normal.X))
                    stepX = normal.X > 0 ? 1 : -1;
                else if (Math.Abs(normal.Y) < Math.Abs(normal.Z))
                    stepZ = normal.Z > 0 ? 1 : -1;

                // Authoritative face check: pick the cube plane the hit point
                // actually lies on. This survives any winding/transform quirk.
                const double half = 0.48;
                double cx = gx + 0.5, cy = 0.5, cz = gz + 0.5;
                double[] faceDist = new double[]
                {
                    Math.Abs(hitPoint.X - (cx - half)), Math.Abs(hitPoint.X - (cx + half)),
                    Math.Abs(hitPoint.Y - (cy - half)), Math.Abs(hitPoint.Y - (cy + half)),
                    Math.Abs(hitPoint.Z - (cz - half)), Math.Abs(hitPoint.Z - (cz + half))
                };
                int face = 0;
                for (int i = 1; i < faceDist.Length; i++)
                    if (faceDist[i] < faceDist[face]) face = i;

                if (face == 2 || face == 3) return false; // top/bottom: no ground-level neighbour
                if (face == 0) stepX = -1;
                else if (face == 1) stepX = 1;
                else if (face == 4) stepZ = -1;
                else if (face == 5) stepZ = 1;

                tx = gx + stepX;
                tz = gz + stepZ;
                return tx >= 0 && tx < GameModel.Size && tz >= 0 && tz < GameModel.Size;
            }

            return TryPickGround(point, out tx, out tz);

        }
        public bool TryPickGround(Point point, out int tx, out int tz)
        {
            tx = -1;
            tz = -1;
            if (viewport == null || viewport.ActualWidth <= 0 || viewport.ActualHeight <= 0) return false;

            double nx = 2.0 * point.X / viewport.ActualWidth - 1.0;
            double ny = 1.0 - 2.0 * point.Y / viewport.ActualHeight;

            Vector3D dir = camera.LookDirection;
            dir.Normalize();
            Vector3D right = Vector3D.CrossProduct(dir, camera.UpDirection);
            if (right.Length < 0.0001) return false;
            right.Normalize();
            Vector3D up = Vector3D.CrossProduct(right, dir);
            up.Normalize();

            double tan = Math.Tan(camera.FieldOfView * Math.PI / 360.0);
            double aspect = viewport.ActualWidth / viewport.ActualHeight;
            dir = dir + right * (nx * tan * aspect) + up * (ny * tan);
            dir.Normalize();

            if (Math.Abs(dir.Y) < 0.00001) return false;
            double t = -camera.Position.Y / dir.Y;
            if (t <= 0) return false;

            Point3D p = camera.Position + dir * t;
            tx = (int)Math.Floor(p.X);
            tz = (int)Math.Floor(p.Z);
            return tx >= 0 && tx < GameModel.Size && tz >= 0 && tz < GameModel.Size;
        }

        public bool TryWorldToViewport(double x, double y, double z, out Point point)
        {
            point = new Point();
            if (viewport == null || viewport.ActualWidth <= 0 || viewport.ActualHeight <= 0 || camera == null) return false;

            Vector3D f = camera.LookDirection;
            if (f.Length < 0.000001) return false;
            f.Normalize();
            Vector3D right = Vector3D.CrossProduct(f, camera.UpDirection);
            if (right.Length < 0.000001) return false;
            right.Normalize();
            Vector3D up = Vector3D.CrossProduct(right, f);
            up.Normalize();

            Vector3D v = new Vector3D(x - camera.Position.X, y - camera.Position.Y, z - camera.Position.Z);
            double depth = Vector3D.DotProduct(v, f);
            if (depth <= camera.NearPlaneDistance || depth > camera.FarPlaneDistance) return false;

            double tan = Math.Tan(camera.FieldOfView * Math.PI / 360.0);
            double aspect = viewport.ActualWidth / viewport.ActualHeight;
            double nx = Vector3D.DotProduct(v, right) / (depth * tan * aspect);
            double ny = Vector3D.DotProduct(v, up) / (depth * tan);
            if (nx < -1.3 || nx > 1.3 || ny < -1.3 || ny > 1.3) return false;

            point = new Point((nx + 1.0) * viewport.ActualWidth / 2.0,
                              (1.0 - ny) * viewport.ActualHeight / 2.0);
            return true;
        }

        public string HitTest(Point point, out bool isGenerator)
        {
            isGenerator = false;
            List<GeometryModel3D> hits = new List<GeometryModel3D>();
            VisualTreeHelper.HitTest(
                viewport,
                null,
                delegate(HitTestResult r)
                {
                    RayMeshGeometry3DHitTestResult mr = r as RayMeshGeometry3DHitTestResult;
                    if (mr != null && mr.ModelHit is GeometryModel3D) hits.Add((GeometryModel3D)mr.ModelHit);
                    return HitTestResultBehavior.Continue;
                },
                new PointHitTestParameters(point));

            foreach (GeometryModel3D model in hits)
            {
                string cell;
                if (modelToCell.TryGetValue(model, out cell))
                {
                    isGenerator = true;
                    return cell;
                }
            }
            return null;
        }
    }
}
