// snipping-buddy: auf den (eingefrorenen) Bildschirm schreiben und zeichnen, danach mit dem Snipping Tool aufnehmen.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;

enum Werkzeug { Auswahl, Text, Rechteck, Rund, Ellipse, Wolke, Sprechblase, Linie, Pfeil, Doppelpfeil, Freihand, Haken, Unschaerfe }

// Einstellungen, die für neue Elemente gelten
class Stil
{
    public Color Farbe = Color.FromArgb(255, 176, 0);
    public float Strich = 2f;
    public int TextStaerke = 1;       // 1 = normale Schrift, höher = dickere Buchstaben
    public float Groesse = 32f;
    public string Schrift = "Segoe UI";
    public bool Fett;
    public bool Kursiv;
    public bool Gefuellt;
    public int Deckung = 100;         // Deckkraft der Füllung in Prozent
    public bool Schatten;             // dunkle Kontur um Text
    public Stil Kopie() { return (Stil)MemberwiseClone(); }
}

abstract class Element
{
    public Stil Stil;

    public abstract void Zeichnen(Graphics g, bool marke);
    public abstract bool Trifft(Point p);
    public abstract void Verschieben(int dx, int dy);
    public virtual PointF[] Griffe() { return new PointF[0]; }
    public virtual void ZieheGriff(int nr, Point p, bool umschalt) { }

    // Dunkle bzw. helle Kontur, damit alles auf jedem Hintergrund lesbar bleibt
    protected Color Rand
    {
        get { return Stil.Farbe.GetBrightness() < 0.25f ? Color.FromArgb(170, 255, 255, 255) : Color.FromArgb(170, 0, 0, 0); }
    }

    protected static Pen Stift(Color f, float breite)
    {
        Pen p = new Pen(f, breite);
        p.LineJoin = LineJoin.Round;
        p.StartCap = LineCap.Round;
        p.EndCap = LineCap.Round;
        return p;
    }

    protected void Umriss(Graphics g, GraphicsPath pfad)
    {
        using (Pen a = Stift(Rand, Stil.Strich + 3)) g.DrawPath(a, pfad);
        using (Pen b = Stift(Stil.Farbe, Stil.Strich)) g.DrawPath(b, pfad);
    }
}

class TextElement : Element
{
    public string Text = "";
    public Point Ort;
    public int Marke; // Position der Schreibmarke im Text

    public void Einfuegen(string s)
    {
        Marke = Math.Min(Marke, Text.Length);
        Text = Text.Insert(Marke, s);
        Marke += s.Length;
    }

    public void Rueckwaerts() { if (Marke > 0) Text = Text.Remove(--Marke, 1); }
    public void Vorwaerts() { if (Marke < Text.Length) Text = Text.Remove(Marke, 1); }

    float Zeilenhoehe
    {
        get
        {
            using (FontFamily f = new FontFamily(Stil.Schrift))
            {
                FontStyle art = f.IsStyleAvailable(FontStyle.Regular) ? FontStyle.Regular : FontStyle.Bold;
                return Stil.Groesse * f.GetLineSpacing(art) / f.GetEmHeight(art);
            }
        }
    }

    // x-Koordinate, an der die Schreibmarke nach "davor" steht
    float MarkeX(string davor)
    {
        using (GraphicsPath strich = Pfad("|"))
        using (GraphicsPath p = Pfad(davor + "|"))
            return p.GetBounds().Right - strich.GetBounds().Width / 2;
    }

    int Zeilenanfang(int pos) { return pos <= 0 ? 0 : Text.LastIndexOf('\n', pos - 1) + 1; }

    int Zeilenende(int pos)
    {
        int e = Text.IndexOf('\n', pos);
        return e < 0 ? Text.Length : e;
    }

    // Stelle in der Zeile ab "anfang", die x am nächsten liegt
    int StelleBei(int anfang, float x)
    {
        int beste = anfang, ende = Zeilenende(anfang);
        float abstand = float.MaxValue;
        for (int i = anfang; i <= ende; i++)
        {
            float d = Math.Abs(MarkeX(Text.Substring(anfang, i - anfang)) - x);
            if (d < abstand) { abstand = d; beste = i; }
        }
        return beste;
    }

    public void SetzeMarke(Point p)
    {
        int zeile = (int)((p.Y - Ort.Y) / Zeilenhoehe), anfang = 0;
        for (int i = 0; i < zeile; i++)
        {
            int ende = Zeilenende(anfang);
            if (ende >= Text.Length) break;
            anfang = ende + 1;
        }
        Marke = StelleBei(anfang, p.X);
    }

    public void Bewege(Keys taste)
    {
        Marke = Math.Min(Marke, Text.Length);
        int anfang = Zeilenanfang(Marke), ende = Zeilenende(Marke);
        if (taste == Keys.Left) Marke = Math.Max(0, Marke - 1);
        else if (taste == Keys.Right) Marke = Math.Min(Text.Length, Marke + 1);
        else if (taste == Keys.Home) Marke = anfang;
        else if (taste == Keys.End) Marke = ende;
        else
        {
            float x = MarkeX(Text.Substring(anfang, Marke - anfang));
            if (taste == Keys.Up && anfang > 0) Marke = StelleBei(Zeilenanfang(anfang - 1), x);
            else if (taste == Keys.Down && ende < Text.Length) Marke = StelleBei(ende + 1, x);
        }
    }

    GraphicsPath Pfad(string text)
    {
        GraphicsPath p = new GraphicsPath();
        FontStyle art = (Stil.Fett ? FontStyle.Bold : FontStyle.Regular) | (Stil.Kursiv ? FontStyle.Italic : FontStyle.Regular);
        using (FontFamily f = new FontFamily(Stil.Schrift))
        {
            if (!f.IsStyleAvailable(art)) art = f.IsStyleAvailable(FontStyle.Regular) ? FontStyle.Regular : FontStyle.Bold;
            p.AddString(text, f, (int)art, Stil.Groesse, Ort, StringFormat.GenericDefault);
        }
        return p;
    }

    public override void Zeichnen(Graphics g, bool marke)
    {
        float dicke = (Stil.TextStaerke - 1) * Stil.Groesse * 0.022f;
        using (GraphicsPath p = Pfad(Text))
        using (SolidBrush b = new SolidBrush(Stil.Farbe))
        {
            if (Stil.Schatten)
                using (Pen a = Stift(Stil.Farbe.GetBrightness() < 0.25f ? Color.White : Color.FromArgb(230, 0, 0, 0), Math.Max(3f, Stil.Groesse / 7f) + dicke))
                    g.DrawPath(a, p);
            if (dicke > 0)
                using (Pen d = Stift(Stil.Farbe, dicke)) g.DrawPath(d, p);
            g.FillPath(b, p);
        }
        if (marke)
        {
            int stelle = Math.Min(Marke, Text.Length), anfang = Zeilenanfang(stelle);
            float x = MarkeX(Text.Substring(anfang, stelle - anfang)), h = Zeilenhoehe;
            float y = Ort.Y;
            for (int i = 0; i < anfang; i++) if (Text[i] == '\n') y += h;
            using (Pen a = new Pen(Color.Black, 4)) g.DrawLine(a, x, y + h * 0.12f, x, y + h * 0.92f);
            using (Pen w = new Pen(Color.White, 2)) g.DrawLine(w, x, y + h * 0.12f, x, y + h * 0.92f);
        }
    }

    public RectangleF Ausdehnung()
    {
        using (GraphicsPath p = Pfad(Text.Length == 0 ? "I" : Text + "|")) return p.GetBounds();
    }

    public override bool Trifft(Point pt)
    {
        using (GraphicsPath p = Pfad(Text.Length == 0 ? "I" : Text))
        {
            RectangleF r = p.GetBounds();
            r.Inflate(8, 8);
            return r.Contains(pt);
        }
    }

    public override void Verschieben(int dx, int dy) { Ort.Offset(dx, dy); }
}

class FormElement : Element
{
    public Werkzeug Art;
    public Point A, B;      // gegenüberliegende Ecken
    public Point Spitze;    // nur Sprechblase

    public RectangleF Feld
    {
        get { return RectangleF.FromLTRB(Math.Min(A.X, B.X), Math.Min(A.Y, B.Y), Math.Max(A.X, B.X), Math.Max(A.Y, B.Y)); }
    }

    GraphicsPath Pfad()
    {
        GraphicsPath p = new GraphicsPath();
        RectangleF r = Feld;
        if (r.Width < 2) r.Width = 2;
        if (r.Height < 2) r.Height = 2;
        if (Art == Werkzeug.Rechteck) p.AddRectangle(r);
        else if (Art == Werkzeug.Ellipse) p.AddEllipse(r);
        else if (Art == Werkzeug.Wolke) Wolke(p, r);
        else if (Art == Werkzeug.Haken) p.AddLines(new PointF[] {
            new PointF(r.X, r.Y + r.Height * 0.55f), new PointF(r.X + r.Width * 0.36f, r.Bottom), new PointF(r.Right, r.Y) });
        else Rundes(p, r, Art == Werkzeug.Sprechblase);
        return p;
    }

    static void Wolke(GraphicsPath p, RectangleF r)
    {
        // Bögen entlang einer Ellipse, die nach außen gewölbt sind
        float rx = r.Width * 0.42f, ry = r.Height * 0.38f;
        float mx = r.X + r.Width / 2, my = r.Y + r.Height / 2;
        int n = Math.Max(7, Math.Min(16, (int)((rx + ry) / 28)));
        for (int i = 0; i < n; i++)
        {
            double w0 = 2 * Math.PI * i / n, w1 = 2 * Math.PI * (i + 1) / n;
            PointF a = new PointF(mx + rx * (float)Math.Cos(w0), my + ry * (float)Math.Sin(w0));
            PointF b = new PointF(mx + rx * (float)Math.Cos(w1), my + ry * (float)Math.Sin(w1));
            float sehne = (float)Math.Sqrt((b.X - a.X) * (b.X - a.X) + (b.Y - a.Y) * (b.Y - a.Y));
            if (sehne < 0.5f) continue;
            float nx = (b.Y - a.Y) / sehne, ny = -(b.X - a.X) / sehne;
            float k = sehne * 0.55f;
            p.AddBezier(a, new PointF(a.X + nx * k, a.Y + ny * k), new PointF(b.X + nx * k, b.Y + ny * k), b);
        }
        p.CloseFigure();
    }

    // Rechteck mit runden Ecken; bei der Sprechblase mit Zacke zur Spitze hin
    void Rundes(GraphicsPath p, RectangleF r, bool blase)
    {
        float e = Math.Max(1, Math.Min(28, Math.Min(r.Width, r.Height) / 3));
        float d = 2 * e;
        int seite = -1; // 0 oben, 1 rechts, 2 unten, 3 links
        if (blase && !r.Contains(Spitze))
        {
            float dx = (Spitze.X - (r.X + r.Width / 2)) / r.Width;
            float dy = (Spitze.Y - (r.Y + r.Height / 2)) / r.Height;
            seite = Math.Abs(dx) > Math.Abs(dy) ? (dx > 0 ? 1 : 3) : (dy > 0 ? 2 : 0);
        }
        p.AddArc(r.X, r.Y, d, d, 180, 90);
        Kante(p, new PointF(r.X + e, r.Y), new PointF(r.Right - e, r.Y), seite == 0);
        p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
        Kante(p, new PointF(r.Right, r.Y + e), new PointF(r.Right, r.Bottom - e), seite == 1);
        p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
        Kante(p, new PointF(r.Right - e, r.Bottom), new PointF(r.X + e, r.Bottom), seite == 2);
        p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
        Kante(p, new PointF(r.X, r.Bottom - e), new PointF(r.X, r.Y + e), seite == 3);
        p.CloseFigure();
    }

    void Kante(GraphicsPath p, PointF von, PointF bis, bool zacke)
    {
        if (!zacke) { p.AddLine(von, bis); return; }
        PointF u = new PointF(von.X + (bis.X - von.X) * 0.3f, von.Y + (bis.Y - von.Y) * 0.3f);
        PointF v = new PointF(von.X + (bis.X - von.X) * 0.55f, von.Y + (bis.Y - von.Y) * 0.55f);
        p.AddLines(new PointF[] { von, u, Spitze, v, bis });
    }

    public override void Zeichnen(Graphics g, bool marke)
    {
        using (GraphicsPath p = Pfad())
        {
            if (Art == Werkzeug.Haken)
            {
                using (Pen a = Stift(Rand, Stil.Strich * 1.8f + 4)) g.DrawPath(a, p);
                using (Pen h = Stift(Stil.Farbe, Stil.Strich * 1.8f)) g.DrawPath(h, p);
                return;
            }
            if (Stil.Gefuellt)
            {
                Color f = Color.FromArgb(Stil.Deckung * 255 / 100, Stil.Farbe);
                using (SolidBrush b = new SolidBrush(f)) g.FillPath(b, p);
            }
            Umriss(g, p);
        }
    }

    public override bool Trifft(Point pt)
    {
        using (GraphicsPath p = Pfad())
        using (Pen s = Stift(Color.Black, Stil.Strich + 12))
            return p.IsOutlineVisible(pt, s) || (Stil.Gefuellt && Art != Werkzeug.Haken && p.IsVisible(pt));
    }

    public override void Verschieben(int dx, int dy) { A.Offset(dx, dy); B.Offset(dx, dy); Spitze.Offset(dx, dy); }

    public override PointF[] Griffe()
    {
        RectangleF r = Feld;
        PointF ecke = new PointF(r.Right, r.Bottom);
        return Art == Werkzeug.Sprechblase ? new PointF[] { ecke, Spitze } : new PointF[] { ecke };
    }

    public override void ZieheGriff(int nr, Point p, bool umschalt)
    {
        if (nr == 1) { Spitze = p; return; }
        RectangleF r = Feld;
        A = new Point((int)r.X, (int)r.Y);
        if (umschalt)
        {
            int s = Math.Max(Math.Abs(p.X - A.X), Math.Abs(p.Y - A.Y));
            p = new Point(A.X + s, A.Y + s);
        }
        B = p;
    }
}

// Verwischt den Bildschirmausschnitt darunter; die Linienstärke bestimmt, wie stark
class UnschaerfeElement : FormElement
{
    public Bitmap Quelle;

    public override void Zeichnen(Graphics g, bool marke)
    {
        Rectangle r = Rectangle.Intersect(Rectangle.Round(Feld), new Rectangle(Point.Empty, Quelle.Size));
        if (r.Width < 2 || r.Height < 2) return;
        int block = 8 + (int)Stil.Strich * 2;
        GraphicsState alt = g.Save();
        using (Bitmap klein = new Bitmap(Math.Max(1, r.Width / block), Math.Max(1, r.Height / block)))
        using (ImageAttributes rand = new ImageAttributes())
        {
            rand.SetWrapMode(WrapMode.TileFlipXY); // sonst werden die Ränder durchsichtig
            using (Graphics k = Graphics.FromImage(klein))
            {
                k.InterpolationMode = InterpolationMode.HighQualityBilinear;
                k.PixelOffsetMode = PixelOffsetMode.Half;
                k.DrawImage(Quelle, new Rectangle(Point.Empty, klein.Size), r.X, r.Y, r.Width, r.Height, GraphicsUnit.Pixel, rand);
            }
            g.InterpolationMode = InterpolationMode.HighQualityBilinear;
            g.PixelOffsetMode = PixelOffsetMode.Half;
            g.DrawImage(klein, r, 0, 0, klein.Width, klein.Height, GraphicsUnit.Pixel, rand);
        }
        g.Restore(alt);
        if (marke)
            using (Pen p = new Pen(Color.Yellow, 1)) { p.DashStyle = DashStyle.Dash; g.DrawRectangle(p, r); }
    }

    public override bool Trifft(Point pt) { return Feld.Contains(pt); }
}

class LinienElement : Element
{
    public Point A, B;
    public int Spitzen; // 0, 1 (am Ende) oder 2
    public float Kopf;  // feste Spitzenlänge für die Palettensymbole

    public override void Zeichnen(Graphics g, bool marke)
    {
        float dx = B.X - A.X, dy = B.Y - A.Y;
        float l = (float)Math.Sqrt(dx * dx + dy * dy);
        if (l < 2) return;
        dx /= l; dy /= l;
        float h = Math.Min(l / (Spitzen == 2 ? 2 : 1), 12 + Stil.Strich * 2.6f); // Länge der Spitze
        if (Kopf > 0) h = Kopf;
        PointF a = A, b = B;
        if (Spitzen >= 1) b = new PointF(B.X - dx * h * 0.8f, B.Y - dy * h * 0.8f);
        if (Spitzen == 2) a = new PointF(A.X + dx * h * 0.8f, A.Y + dy * h * 0.8f);
        using (GraphicsPath spitzen = new GraphicsPath())
        {
            if (Spitzen >= 1) Dreieck(spitzen, B, dx, dy, h);
            if (Spitzen == 2) Dreieck(spitzen, A, -dx, -dy, h);
            using (Pen r = Stift(Rand, Stil.Strich + 3))
            {
                g.DrawLine(r, a, b);
                if (Spitzen > 0) g.DrawPath(r, spitzen);
            }
            using (Pen s = Stift(Stil.Farbe, Stil.Strich)) g.DrawLine(s, a, b);
            using (SolidBrush f = new SolidBrush(Stil.Farbe))
                if (Spitzen > 0) g.FillPath(f, spitzen);
        }
    }

    static void Dreieck(GraphicsPath p, PointF spitze, float dx, float dy, float h)
    {
        PointF fuss = new PointF(spitze.X - dx * h, spitze.Y - dy * h);
        float q = h * 0.5f;
        p.StartFigure();
        p.AddPolygon(new PointF[] { spitze, new PointF(fuss.X - dy * q, fuss.Y + dx * q), new PointF(fuss.X + dy * q, fuss.Y - dx * q) });
    }

    public override bool Trifft(Point p)
    {
        using (GraphicsPath g = new GraphicsPath())
        using (Pen s = Stift(Color.Black, Stil.Strich + 14))
        {
            g.AddLine(A, B);
            return g.IsOutlineVisible(p, s);
        }
    }

    public override void Verschieben(int dx, int dy) { A.Offset(dx, dy); B.Offset(dx, dy); }
    public override PointF[] Griffe() { return new PointF[] { A, B }; }

    public override void ZieheGriff(int nr, Point p, bool umschalt)
    {
        Point fest = nr == 0 ? B : A;
        if (umschalt) // auf 45-Grad-Schritte einrasten
        {
            double w = Math.Round(Math.Atan2(p.Y - fest.Y, p.X - fest.X) / (Math.PI / 4)) * (Math.PI / 4);
            double l = Math.Sqrt(Math.Pow(p.X - fest.X, 2) + Math.Pow(p.Y - fest.Y, 2));
            p = new Point(fest.X + (int)Math.Round(l * Math.Cos(w)), fest.Y + (int)Math.Round(l * Math.Sin(w)));
        }
        if (nr == 0) A = p; else B = p;
    }
}

class FreihandElement : Element
{
    public List<Point> Punkte = new List<Point>();

    GraphicsPath Pfad()
    {
        GraphicsPath p = new GraphicsPath();
        if (Punkte.Count > 1) p.AddLines(Punkte.ToArray());
        else p.AddLine(Punkte[0], new Point(Punkte[0].X + 1, Punkte[0].Y));
        return p;
    }

    public override void Zeichnen(Graphics g, bool marke)
    {
        using (GraphicsPath p = Pfad()) Umriss(g, p);
    }

    public override bool Trifft(Point pt)
    {
        using (GraphicsPath p = Pfad())
        using (Pen s = Stift(Color.Black, Stil.Strich + 14))
            return p.IsOutlineVisible(pt, s);
    }

    public override void Verschieben(int dx, int dy)
    {
        for (int i = 0; i < Punkte.Count; i++) Punkte[i] = new Point(Punkte[i].X + dx, Punkte[i].Y + dy);
    }
}

// Knopf, der beim Anklicken keinen Fokus nimmt
class Tastenlos : Button
{
    public bool Angewaehlt;
    public Tastenlos() { SetStyle(ControlStyles.Selectable, false); }

    public void Klick() { OnClick(EventArgs.Empty); }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        if (!Angewaehlt) return;
        using (Pen p = new Pen(Color.Magenta, 3)) e.Graphics.DrawRectangle(p, 2, 2, Width - 5, Height - 5);
    }
}

// Kleine Fenster über dem Bild: Tastatur bleibt beim Text, auf Screenshots unsichtbar
class SchwebeFenster : Form
{
    [DllImport("user32.dll")]
    static extern bool SetWindowDisplayAffinity(IntPtr fenster, uint wert);

    public SchwebeFenster()
    {
        AutoScaleMode = AutoScaleMode.None;
        StartPosition = FormStartPosition.Manual;
        TopMost = true;
        ShowInTaskbar = false;
    }

    protected override bool ShowWithoutActivation { get { return true; } }

    protected override CreateParams CreateParams
    {
        get { CreateParams c = base.CreateParams; c.ExStyle |= 0x08000000; return c; } // WS_EX_NOACTIVATE
    }

    protected override void WndProc(ref Message m)
    {
        if (m.Msg == 0x21) { m.Result = (IntPtr)3; return; } // WM_MOUSEACTIVATE -> MA_NOACTIVATE
        base.WndProc(ref m);
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        SetWindowDisplayAffinity(Handle, 0x11); // WDA_EXCLUDEFROMCAPTURE
    }
}

// Bedienleiste mit Werkzeugen und Einstellungen
class Palette : SchwebeFenster
{
    public static readonly string[] Schriften = { "Segoe UI", "Arial", "Times New Roman", "Consolas", "Comic Sans MS", "Impact" };

    readonly float f = 1;
    readonly Label groesse = new Label(), strich = new Label(), deckung = new Label(), hilfe = new Label();
    readonly List<Tastenlos> alle = new List<Tastenlos>();
    int fokus = -1;
    readonly List<Button> farben = new List<Button>(), werkzeuge = new List<Button>(), schriften = new List<Button>();
    readonly Button fett, kursiv, schatten, fuellen;
    readonly ToolTip tipp = new ToolTip();

    public Palette(Fenster haupt)
    {
        AutoScaleMode = AutoScaleMode.None;
        FormBorderStyle = FormBorderStyle.FixedToolWindow;
        StartPosition = FormStartPosition.Manual;
        Text = "snipping-buddy";
        TopMost = true;
        ShowInTaskbar = false;
        BackColor = Color.FromArgb(38, 42, 49);
        ForeColor = Color.White;
        using (Graphics g = CreateGraphics()) f = g.DpiX / 96f;
        Font = new Font("Segoe UI", 13 * f, GraphicsUnit.Pixel);

        // Werkzeuge, sechs je Reihe
        string[] namen = { "Auswählen / verschieben", "Text", "Rechteck", "Rechteck mit runden Ecken", "Kreis / Ellipse (Umschalt = Kreis)",
            "Wolke", "Sprechblase (gelben Punkt an der Zacke ziehen)", "Strich", "Pfeil mit einer Spitze", "Pfeil mit zwei Spitzen", "Freihand", "OK-Häkchen (Klick oder aufziehen)", "Unschärfe" };
        string[] tasten = { "Alt+1 oder M", "Alt+2 oder T", "Alt+3", "Alt+4", "Alt+5", "Alt+6", "Strg+1", "Strg+2", "Strg+3", "Strg+4", "Strg+5", "Strg+6", "B oder Alt+B" };
        for (int i = 0; i < namen.Length; i++)
        {
            Werkzeug w = (Werkzeug)i;
            Button b = Knopf("", 8 + (i % 6) * 44, 8 + (i / 6) * 38, 40, 34);
            b.Image = Symbol(w, (int)(28 * f), (int)(24 * f));
            b.Click += delegate { haupt.Waehle(w); };
            tipp.SetToolTip(b, namen[i] + "  [" + tasten[i] + "]");
            werkzeuge.Add(b);
        }

        fuellen = Knopf("", 140, 84, 40, 34);
        Bitmap quadrat = new Bitmap(Px(16), Px(14));
        using (Graphics g = Graphics.FromImage(quadrat)) g.Clear(Color.Gainsboro);
        fuellen.Image = quadrat;
        tipp.SetToolTip(fuellen, "Füllung für Formen an/aus  [F oder Alt+F]");
        fuellen.Click += delegate { haupt.FuellungUmschalten(); };

        Beschriftung("B Unschärfe", 50, 87, 88);
        Beschriftung("F Füllen", 182, 87, 72);

        for (int i = 0; i < Fenster.Farben.Length; i++)
        {
            Color c = Fenster.Farben[i];
            Button b = Knopf("", 8 + i * 38, 126, 35, 28);
            b.BackColor = c;
            b.Text = (i + 1).ToString();
            b.ForeColor = c.GetBrightness() < 0.45f ? Color.White : Color.Black;
            b.Click += delegate { haupt.SetzeFarbe(c); };
            farben.Add(b);
        }

        Beschriftung("Strich", 8, 160, 42);
        Knopf("−", 50, 160, 28, 28).Click += delegate { haupt.Staerke(-1); };
        Anzeige(strich, 78, 160, 26);
        Knopf("+", 104, 160, 28, 28).Click += delegate { haupt.Staerke(1); };

        Button weniger = Knopf("−", 140, 160, 28, 28);
        weniger.Click += delegate { haupt.Aendern(delegate(Stil s) { s.Deckung = Math.Max(10, s.Deckung - 10); }); };
        Anzeige(deckung, 168, 160, 68);
        Button mehr = Knopf("+", 236, 160, 28, 28);
        mehr.Click += delegate { haupt.Aendern(delegate(Stil s) { s.Deckung = Math.Min(100, s.Deckung + 10); }); };
        foreach (Control c in new Control[] { weniger, deckung, mehr }) tipp.SetToolTip(c, "Deckkraft der Füllung");

        for (int i = 0; i < Schriften.Length; i++)
        {
            string name = Schriften[i];
            Button b = Knopf("Ab", 8 + i * 44, 196, 40, 32);
            b.Font = new Font(name, 15 * f, GraphicsUnit.Pixel);
            b.Click += delegate { haupt.Aendern(delegate(Stil s) { s.Schrift = name; }); };
            tipp.SetToolTip(b, name);
            schriften.Add(b);
        }

        fett = Knopf("F", 8, 234, 30, 28);
        fett.Font = new Font("Segoe UI", 14 * f, FontStyle.Bold, GraphicsUnit.Pixel);
        fett.Click += delegate { haupt.Aendern(delegate(Stil s) { s.Fett = !s.Fett; }); };
        tipp.SetToolTip(fett, "Fett");
        kursiv = Knopf("K", 42, 234, 30, 28);
        kursiv.Font = new Font("Segoe UI", 14 * f, FontStyle.Italic, GraphicsUnit.Pixel);
        kursiv.Click += delegate { haupt.Aendern(delegate(Stil s) { s.Kursiv = !s.Kursiv; }); };
        tipp.SetToolTip(kursiv, "Kursiv");
        schatten = Knopf("S", 76, 234, 30, 28);
        schatten.Click += delegate { haupt.SchattenUmschalten(); };
        tipp.SetToolTip(schatten, "Schatten um den Text an/aus");
        Knopf("A−", 112, 234, 38, 28).Click += delegate { haupt.Aendern(delegate(Stil s) { s.Groesse = Math.Max(12, s.Groesse - 4); }); };
        Anzeige(groesse, 152, 234, 66);
        Knopf("A+", 220, 234, 44, 28).Click += delegate { haupt.Aendern(delegate(Stil s) { s.Groesse = Math.Min(200, s.Groesse + 4); }); };

        Knopf("Aufnehmen", 8, 272, 128, 32).Click += delegate { haupt.Aufnehmen(); };
        Knopf("Beenden", 143, 272, 128, 32).Click += delegate { haupt.Close(); };

        Knopf("Tastenkürzel …", 8, 308, 263, 28).Click += delegate { haupt.KuerzelEinstellen(); };

        hilfe.SetBounds(Px(8), Px(344), Px(264), Px(110));
        hilfe.ForeColor = Color.Silver;
        hilfe.Font = new Font("Segoe UI", 12 * f, GraphicsUnit.Pixel);
        Controls.Add(hilfe);
        ClientSize = new Size(Px(279), Px(458));
    }

    int Px(int v) { return (int)(v * f); }

    Button Knopf(string text, int x, int y, int b, int h)
    {
        Button k = new Tastenlos();
        k.Text = text;
        k.SetBounds(Px(x), Px(y), Px(b), Px(h));
        k.FlatStyle = FlatStyle.Flat;
        k.FlatAppearance.BorderColor = Color.Gray;
        k.TabStop = false;
        k.Cursor = Cursors.Hand;
        Controls.Add(k);
        alle.Add((Tastenlos)k);
        return k;
    }

    // Tab wandert durch alle Knöpfe der Palette
    public bool HatFokus { get { return fokus >= 0; } }

    public void Weiter(int schritt)
    {
        if (fokus >= 0) Marke(false);
        fokus = fokus < 0 ? (schritt > 0 ? 0 : alle.Count - 1) : (fokus + schritt + alle.Count) % alle.Count;
        Marke(true);
    }

    public void Ausloesen() { if (fokus >= 0) alle[fokus].Klick(); }

    public void FokusWeg()
    {
        if (fokus >= 0) Marke(false);
        fokus = -1;
    }

    void Marke(bool an)
    {
        alle[fokus].Angewaehlt = an;
        alle[fokus].Invalidate();
    }

    static string Hinweise(Werkzeug w, bool tippt)
    {
        string a;
        if (tippt) a = "Klick/Pfeile: Marke · Enter: neue Zeile\nStrg+V: einfügen · Esc: Text fertig";
        else if (w == Werkzeug.Auswahl) a = "Ziehen: verschieben · gelbe Punkte: Größe\nEntf: löschen · Strg+Z: zurück";
        else if (w == Werkzeug.Text) a = "Klicken und schreiben\nEnter: neue Zeile";
        else if (w == Werkzeug.Sprechblase) a = "An der Spitze klicken, ziehen, loslassen\nGelbe Punkte: Größe und Spitze";
        else if (w == Werkzeug.Linie || w == Werkzeug.Pfeil || w == Werkzeug.Doppelpfeil) a = "Umschalt: 45°-Schritte";
        else if (w == Werkzeug.Unschaerfe) a = "Bereich aufziehen, er wird verwischt\nMausrad: stärker / schwächer";
        else if (w == Werkzeug.Haken) a = "Klicken setzt ein Häkchen, Aufziehen bestimmt die Größe";
        else if (w == Werkzeug.Freihand) a = "Mit gedrückter Maustaste zeichnen";
        else a = "Umschalt: Quadrat / Kreis";
        string rad = w == Werkzeug.Unschaerfe ? "" : "\nMausrad: Linienstärke, bei Text die Größe";
        return a + rad + (tippt ? "\nFarbe: Strg+Umschalt+1–7" : "\nFarbe: 1–7 · M: bewegen · T: Text · F: füllen") + "\nReihe 1: Alt+1–6 · Reihe 2: Strg+1–6\nTab: Optionen wählen, Enter: auslösen";
    }

    void Anzeige(Label l, int x, int y, int b)
    {
        l.SetBounds(Px(x), Px(y), Px(b), Px(28));
        l.TextAlign = ContentAlignment.MiddleCenter;
        Controls.Add(l);
    }

    void Beschriftung(string text, int x, int y, int b)
    {
        Label l = new Label();
        l.Text = text;
        Anzeige(l, x, y, b);
    }

    // Zeichnet das Werkzeugsymbol mit denselben Klassen wie die echten Formen
    static Bitmap Symbol(Werkzeug w, int b, int h)
    {
        Bitmap bild = new Bitmap(b, h);
        Stil s = new Stil();
        s.Farbe = Color.White;
        s.Strich = 2;
        using (Graphics g = Graphics.FromImage(bild))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            if (w == Werkzeug.Auswahl)
            {
                float k = h / 24f;
                g.FillPolygon(Brushes.White, new PointF[] { new PointF(8 * k, 2 * k), new PointF(8 * k, 20 * k), new PointF(13 * k, 15 * k),
                    new PointF(16 * k, 22 * k), new PointF(19 * k, 21 * k), new PointF(16 * k, 14 * k), new PointF(22 * k, 14 * k) });
            }
            else if (w == Werkzeug.Text)
            {
                using (Font t = new Font("Segoe UI", h, FontStyle.Bold, GraphicsUnit.Pixel))
                {
                    g.TextRenderingHint = TextRenderingHint.AntiAlias;
                    g.DrawString("T", t, Brushes.White, b / 2 - h * 0.43f, -h * 0.18f);
                }
            }
            else if (w == Werkzeug.Unschaerfe)
            {
                int q = h / 4;
                for (int x = 0; x < 5; x++)
                    for (int y = 0; y < 4; y++)
                    {
                        int grau = 90 + ((x * 3 + y * 5) % 7) * 25;
                        using (SolidBrush br = new SolidBrush(Color.FromArgb(grau, grau, grau)))
                            g.FillRectangle(br, (b - 5 * q) / 2 + x * q, y * q, q, q);
                    }
            }
            else
            {
                Element e;
                if (w == Werkzeug.Freihand)
                {
                    FreihandElement x = new FreihandElement();
                    for (int i = 0; i <= 20; i++) x.Punkte.Add(new Point(2 + i * (b - 5) / 20, h / 2 + (int)(Math.Sin(i / 20.0 * 7) * h / 3)));
                    e = x;
                }
                else if (w == Werkzeug.Linie || w == Werkzeug.Pfeil || w == Werkzeug.Doppelpfeil)
                {
                    LinienElement x = new LinienElement();
                    x.A = new Point(3, h - 4); x.B = new Point(b - 4, 3);
                    x.Spitzen = (int)w - (int)Werkzeug.Linie;
                    s.Strich = 1;
                    x.Kopf = h * 0.38f;
                    e = x;
                }
                else
                {
                    FormElement x = new FormElement();
                    x.Art = w;
                    x.A = new Point(2, w == Werkzeug.Sprechblase ? 2 : 4);
                    x.B = new Point(b - 3, w == Werkzeug.Sprechblase ? h - 8 : h - 4);
                    x.Spitze = new Point(4, h - 1);
                    e = x;
                }
                e.Stil = s;
                e.Zeichnen(g, false);
            }
        }
        return bild;
    }

    static void Markiere(Button b, bool an)
    {
        b.FlatAppearance.BorderSize = an ? 3 : 1;
        b.FlatAppearance.BorderColor = an ? Color.DeepSkyBlue : Color.Gray;
    }

    public void Zeige(Werkzeug w, Stil s, bool tippt)
    {
        hilfe.Text = Hinweise(w, tippt);
        groesse.Text = "Text " + (int)s.Groesse;
        strich.Text = (tippt || w == Werkzeug.Text ? s.TextStaerke : (int)s.Strich).ToString();
        deckung.Text = s.Deckung + " %";
        for (int i = 0; i < werkzeuge.Count; i++) Markiere(werkzeuge[i], i == (int)w);
        for (int i = 0; i < farben.Count; i++) Markiere(farben[i], Fenster.Farben[i].ToArgb() == s.Farbe.ToArgb());
        for (int i = 0; i < schriften.Count; i++) Markiere(schriften[i], Schriften[i] == s.Schrift);
        Markiere(fett, s.Fett);
        Markiere(kursiv, s.Kursiv);
        Markiere(schatten, s.Schatten);
        Markiere(fuellen, s.Gefuellt);
    }

    // Das X blendet die Palette nur aus; zurück kommt sie über die gelbe Leiste
    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        if (e.CloseReason == CloseReason.UserClosing) { e.Cancel = true; Hide(); }
        base.OnFormClosing(e);
    }
}

// Gelbe Leiste am oberen Rand, solange das Werkzeug läuft
class Leiste : SchwebeFenster
{
    public Leiste(Fenster haupt)
    {
        FormBorderStyle = FormBorderStyle.None;
        BackColor = Color.FromArgb(255, 210, 40);
        ForeColor = Color.Black;
        float f;
        using (Graphics g = CreateGraphics()) f = g.DpiX / 96f;
        Font = new Font("Segoe UI", 13 * f, GraphicsUnit.Pixel);

        Label l = new Label();
        l.Text = "snipping-buddy ist aktiv";
        l.Font = new Font(Font, FontStyle.Bold);
        l.TextAlign = ContentAlignment.MiddleCenter;
        l.SetBounds((int)(6 * f), (int)(4 * f), (int)(170 * f), (int)(26 * f));
        Controls.Add(l);
        Knopf("Palette", 182, 78, f).Click += delegate { haupt.PaletteZeigen(); };
        Knopf("Beenden (Esc)", 266, 108, f).Click += delegate { haupt.Close(); };
        ClientSize = new Size((int)(380 * f), (int)(34 * f));
    }

    Button Knopf(string text, int x, int breite, float f)
    {
        Button b = new Tastenlos();
        b.Text = text;
        b.SetBounds((int)(x * f), (int)(4 * f), (int)(breite * f), (int)(26 * f));
        b.FlatStyle = FlatStyle.Flat;
        b.BackColor = Color.White;
        b.Cursor = Cursors.Hand;
        Controls.Add(b);
        return b;
    }
}

// Das Kürzel steckt in der Desktop-Verknüpfung; Windows startet das Werkzeug dann selbst
static class Kuerzel
{
    public static string Verknuepfung
    {
        get { return System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), "snipping-buddy.lnk"); }
    }

    // "Ctrl+Alt+S" oder null, wenn die Kombination nicht geeignet ist
    public static string AusTasten(Keys taste, bool strg, bool alt, bool umschalt)
    {
        string name;
        if (taste >= Keys.A && taste <= Keys.Z) name = taste.ToString();
        else if (taste >= Keys.D0 && taste <= Keys.D9) name = ((int)(taste - Keys.D0)).ToString();
        else if (taste >= Keys.F1 && taste <= Keys.F12) name = taste.ToString();
        else return null;

        bool funktionstaste = taste >= Keys.F1 && taste <= Keys.F12;
        if (!funktionstaste && !(strg && (alt || umschalt))) return null;
        // Strg+Alt entspricht AltGr: diese Tasten erzeugen auf deutschen Tastaturen Zeichen wie @ oder €
        if (strg && alt && !umschalt && "QEM234567890".IndexOf(name, StringComparison.Ordinal) >= 0 && name.Length == 1) return null;
        return (strg ? "Ctrl+" : "") + (alt ? "Alt+" : "") + (umschalt ? "Shift+" : "") + name;
    }

    public static string Anzeige(string wert)
    {
        return string.IsNullOrEmpty(wert) ? "keines" : wert.Replace("Ctrl", "Strg").Replace("Shift", "Umschalt");
    }

    static dynamic Oeffne(string pfad)
    {
        dynamic shell = Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell"));
        return shell.CreateShortcut(pfad);
    }

    public static string Lies(string pfad)
    {
        if (!System.IO.File.Exists(pfad)) return "";
        dynamic v = Oeffne(pfad);
        return (string)v.Hotkey;
    }

    public static void Speichere(string pfad, string wert)
    {
        dynamic v = Oeffne(pfad);
        v.TargetPath = Application.ExecutablePath;
        v.WorkingDirectory = System.IO.Path.GetDirectoryName(Application.ExecutablePath);
        v.Hotkey = wert;
        v.Save();
    }
}

class KuerzelDialog : Form
{
    public string Wert;

    public KuerzelDialog(string bisher)
    {
        Wert = bisher;
        Text = "Tastenkürzel zum Starten";
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        StartPosition = FormStartPosition.CenterScreen;
        TopMost = true;
        KeyPreview = true;
        AutoScaleMode = AutoScaleMode.None;
        float f;
        using (Graphics g = CreateGraphics()) f = g.DpiX / 96f;
        Font = new Font("Segoe UI", 13 * f, GraphicsUnit.Pixel);
        ClientSize = new Size((int)(380 * f), (int)(170 * f));

        Label text = new Label();
        text.Text = "Drücke die gewünschte Kombination, z. B. Strg+Alt+S.\nErlaubt: Strg+Alt, Strg+Umschalt oder F1 bis F12.";
        text.SetBounds((int)(16 * f), (int)(12 * f), (int)(350 * f), (int)(44 * f));
        Label wahl = new Label();
        wahl.Text = Kuerzel.Anzeige(bisher);
        wahl.Font = new Font("Segoe UI", 22 * f, FontStyle.Bold, GraphicsUnit.Pixel);
        wahl.TextAlign = ContentAlignment.MiddleCenter;
        wahl.SetBounds((int)(16 * f), (int)(62 * f), (int)(348 * f), (int)(40 * f));
        Controls.Add(text);
        Controls.Add(wahl);

        Button ok = Knopf("Speichern", 16, f, DialogResult.OK);
        Button weg = Knopf("Kein Kürzel", 136, f, DialogResult.None);
        weg.Click += delegate { Wert = ""; wahl.Text = Kuerzel.Anzeige(Wert); };
        Knopf("Abbrechen", 256, f, DialogResult.Cancel);

        KeyDown += delegate(object o, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Escape) { DialogResult = DialogResult.Cancel; return; }
            if (e.KeyCode == Keys.ControlKey || e.KeyCode == Keys.ShiftKey || e.KeyCode == Keys.Menu) return;
            string neu = Kuerzel.AusTasten(e.KeyCode, e.Control, e.Alt, e.Shift);
            if (neu == null) { wahl.Text = "nicht möglich"; Wert = bisher; ok.Enabled = false; }
            else { wahl.Text = Kuerzel.Anzeige(neu); Wert = neu; ok.Enabled = true; }
            e.SuppressKeyPress = true;
        };
    }

    Button Knopf(string text, int x, float f, DialogResult ergebnis)
    {
        Button b = new Tastenlos();
        b.Text = text;
        b.SetBounds((int)(x * f), (int)(120 * f), (int)(108 * f), (int)(32 * f));
        b.DialogResult = ergebnis;
        b.Click += delegate { if (ergebnis != DialogResult.None) DialogResult = ergebnis; };
        Controls.Add(b);
        return b;
    }
}

class Fenster : Form
{
    [DllImport("user32.dll")]
    static extern bool AddClipboardFormatListener(IntPtr fenster);

    public static readonly Color[] Farben = { Color.FromArgb(255, 176, 0), Color.FromArgb(235, 45, 45), Color.Yellow,
        Color.FromArgb(40, 200, 90), Color.FromArgb(40, 140, 255), Color.White, Color.Black };

    readonly Bitmap bild;
    readonly List<Element> elemente = new List<Element>();
    readonly Stil stil = new Stil();
    Werkzeug werkzeug = Werkzeug.Text;
    Element aktiv;
    FormElement rahmen; // Sprechblase, deren Text gerade geschrieben wird
    Palette palette;
    Leiste leiste;
    bool marke = true;

    // laufende Mausaktion
    int griff = -1;
    bool zieht, neu;
    Point letzte;
    readonly List<TextElement> mit = new List<TextElement>();

    public Fenster(Bitmap hintergrund, Rectangle flaeche)
    {
        bild = hintergrund;
        AutoScaleMode = AutoScaleMode.None;
        FormBorderStyle = FormBorderStyle.None;
        StartPosition = FormStartPosition.Manual;
        Bounds = flaeche;
        TopMost = true;
        DoubleBuffered = true;
        KeyPreview = true;
        Cursor = Cursors.IBeam;
        Text = "snipping-buddy";

        ContextMenuStrip m = new ContextMenuStrip();
        m.Items.Add("Markiertes löschen (Entf)", null, delegate { Loeschen(); });
        m.Items.Add("Rückgängig (Strg+Z)", null, delegate { Zurueck(); });
        m.Items.Add("Alles löschen", null, delegate { elemente.Clear(); aktiv = null; rahmen = null; Anzeigen(); });
        m.Items.Add(new ToolStripSeparator());
        m.Items.Add("Aufnehmen", null, delegate { Aufnehmen(); });
        m.Items.Add("Beenden (Esc)", null, delegate { Close(); });
        ContextMenuStrip = m;
    }

    // Sprechblase: die Spitze bleibt am Klickpunkt, ein Kasten in Standardgröße folgt dem Mauszeiger
    static void Standardkasten(FormElement x, Point p)
    {
        x.A = new Point(p.X - 90, p.Y - 40);
        x.B = new Point(p.X + 90, p.Y + 40);
    }

    // Stil des markierten Elements, sonst der für neue
    Stil Aktuell { get { return aktiv != null ? aktiv.Stil : stil; } }

    // Element, dessen gelbe Punkte gezeigt werden
    Element Griffziel { get { return rahmen != null ? rahmen : aktiv; } }

    public void Aendern(Action<Stil> aenderung)
    {
        Stil vorher = Aktuell.Kopie();
        aenderung(Aktuell);
        Stil nachher = Aktuell;
        if (rahmen != null) aenderung(rahmen.Stil);

        // Was sich geändert hat, gilt auch für die nächsten Elemente
        if (aktiv != null)
        {
            if (nachher.Farbe != vorher.Farbe) stil.Farbe = nachher.Farbe;
            if (nachher.Strich != vorher.Strich) stil.Strich = nachher.Strich;
            if (nachher.TextStaerke != vorher.TextStaerke) stil.TextStaerke = nachher.TextStaerke;
            if (nachher.Groesse != vorher.Groesse) stil.Groesse = nachher.Groesse;
            if (nachher.Schrift != vorher.Schrift) stil.Schrift = nachher.Schrift;
            if (nachher.Fett != vorher.Fett) stil.Fett = nachher.Fett;
            if (nachher.Kursiv != vorher.Kursiv) stil.Kursiv = nachher.Kursiv;
            if (nachher.Gefuellt != vorher.Gefuellt) stil.Gefuellt = nachher.Gefuellt;
            if (nachher.Deckung != vorher.Deckung) stil.Deckung = nachher.Deckung;
        }

        bool flaeche = nachher.Farbe != vorher.Farbe || nachher.Gefuellt != vorher.Gefuellt || nachher.Deckung != vorher.Deckung;
        FormElement form = rahmen != null ? rahmen : aktiv as FormElement;
        if (form != null && flaeche && (form.Stil.Gefuellt || vorher.Gefuellt))
            foreach (Element el in elemente)
            {
                TextElement t = el as TextElement;
                if (t != null && form.Feld.Contains(t.Ort)) Textfarbe(form, t.Stil);
            }
        Anpassen();
        Anzeigen();
    }

    // Auf deckender Füllung schwarz oder weiß ohne Schatten, sonst in der Farbe der Form
    void Textfarbe(FormElement form, Stil text)
    {
        Color f = form.Stil.Farbe;
        if (form.Stil.Gefuellt && form.Stil.Deckung >= 50)
        {
            text.Farbe = f.R * 0.299 + f.G * 0.587 + f.B * 0.114 > 140 ? Color.Black : Color.White;
            text.Schatten = false;
        }
        else
        {
            text.Farbe = f;
            text.Schatten = stil.Schatten;
        }
    }

    // − / + in der Palette: bei Text die Buchstabendicke, sonst die Linienstärke
    public void Staerke(int r)
    {
        bool text = aktiv is TextElement || (aktiv == null && werkzeug == Werkzeug.Text);
        if (text) Aendern(delegate(Stil s) { s.TextStaerke = Math.Max(1, Math.Min(10, s.TextStaerke + r)); });
        else Aendern(delegate(Stil s) { s.Strich = Math.Max(1, Math.Min(40, s.Strich + r)); });
    }

    // Eigener Weg, damit das automatische Aus in gefüllten Formen nicht für neue Texte gilt
    public void SchattenUmschalten()
    {
        bool neuerWert = !Aktuell.Schatten;
        Aktuell.Schatten = neuerWert;
        stil.Schatten = neuerWert;
        Anzeigen();
    }

    public void FuellungUmschalten() { Aendern(delegate(Stil s) { s.Gefuellt = !s.Gefuellt; }); }

    public void SetzeFarbe(Color c) { Aendern(delegate(Stil s) { s.Farbe = c; }); }

    public void Waehle(Werkzeug w)
    {
        Abschliessen();
        werkzeug = w;
        Cursor = Zeiger();
        Anzeigen();
    }

    Cursor Zeiger()
    {
        return werkzeug == Werkzeug.Text ? Cursors.IBeam : werkzeug == Werkzeug.Auswahl ? Cursors.Default : Cursors.Cross;
    }

    void Anzeigen()
    {
        if (palette != null) palette.Zeige(werkzeug, Aktuell, aktiv is TextElement);
        Invalidate();
    }

    public void PaletteZeigen()
    {
        if (!palette.Visible) palette.Show(this);
        Activate();
    }

    public void KuerzelEinstellen()
    {
        try
        {
            using (KuerzelDialog d = new KuerzelDialog(Kuerzel.Lies(Kuerzel.Verknuepfung)))
            {
                palette.Hide();
                if (d.ShowDialog(this) == DialogResult.OK) Kuerzel.Speichere(Kuerzel.Verknuepfung, d.Wert);
            }
        }
        catch (Exception e) { MessageBox.Show(this, "Das Kürzel ließ sich nicht speichern:\n" + e.Message); }
        finally { palette.Show(); Activate(); }
    }

    public void Aufnehmen()
    {
        Abschliessen();
        Refresh();
        try { System.Diagnostics.Process.Start("ms-screenclip:"); }
        catch (Exception e) { MessageBox.Show(this, "Snipping Tool lässt sich nicht starten:\n" + e.Message); }
    }

    // Markierung aufheben; leere Texte verschwinden
    void Abschliessen()
    {
        TextElement t = aktiv as TextElement;
        if (t != null && t.Text.Trim().Length == 0) elemente.Remove(t);
        aktiv = null;
        rahmen = null;
        Invalidate();
    }

    void Loeschen()
    {
        if (aktiv == null) return;
        elemente.Remove(aktiv);
        aktiv = null;
        rahmen = null;
        Anzeigen();
    }

    void Zurueck()
    {
        if (elemente.Count == 0) return;
        elemente.RemoveAt(elemente.Count - 1);
        aktiv = null;
        rahmen = null;
        Anzeigen();
    }

    Element Treffer(Point p)
    {
        // Unschärfe liegt unter allem und wird deshalb zuletzt geprüft
        for (int i = elemente.Count - 1; i >= 0; i--)
            if (!(elemente[i] is UnschaerfeElement) && elemente[i].Trifft(p)) return elemente[i];
        for (int i = elemente.Count - 1; i >= 0; i--)
            if (elemente[i].Trifft(p)) return elemente[i];
        return null;
    }

    int GriffBei(Point p)
    {
        if (Griffziel == null) return -1;
        PointF[] g = Griffziel.Griffe();
        for (int i = g.Length - 1; i >= 0; i--)
            if (Math.Abs(g[i].X - p.X) <= 10 && Math.Abs(g[i].Y - p.Y) <= 10) return i;
        return -1;
    }

    Element Neues(Point p)
    {
        if (werkzeug == Werkzeug.Text)
        {
            TextElement t = new TextElement();
            t.Ort = new Point(p.X, p.Y - (int)(stil.Groesse * 0.7f));
            return t;
        }
        if (werkzeug == Werkzeug.Freihand)
        {
            FreihandElement f = new FreihandElement();
            f.Punkte.Add(p);
            return f;
        }
        if (werkzeug == Werkzeug.Linie || werkzeug == Werkzeug.Pfeil || werkzeug == Werkzeug.Doppelpfeil)
        {
            LinienElement l = new LinienElement();
            l.A = l.B = p;
            l.Spitzen = (int)werkzeug - (int)Werkzeug.Linie;
            return l;
        }
        FormElement x;
        if (werkzeug == Werkzeug.Unschaerfe)
        {
            UnschaerfeElement u = new UnschaerfeElement();
            u.Quelle = bild;
            x = u;
        }
        else x = new FormElement();
        x.Art = werkzeug;
        x.A = x.B = x.Spitze = p;
        return x;
    }

    bool Greift(Element t)
    {
        return t != null && (werkzeug == Werkzeug.Auswahl ||
            (t is TextElement && (werkzeug == Werkzeug.Text || werkzeug == Werkzeug.Sprechblase || t == aktiv)));
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        mit.Clear();
        if (palette != null) palette.FokusWeg();
        Element t = Treffer(e.Location);
        if (e.Button == MouseButtons.Right)
        {
            if (t != null) { if (t != aktiv) Abschliessen(); aktiv = t; Anzeigen(); }
            return;
        }
        if (e.Button != MouseButtons.Left) return;

        marke = true;
        neu = false;
        letzte = e.Location;
        griff = GriffBei(e.Location);
        if (griff >= 0) return;

        // Nur Auswahl- und Textwerkzeug greifen Vorhandenes; Zeichenwerkzeuge zeichnen immer
        if (werkzeug == Werkzeug.Auswahl || Greift(t))
        {
            if (t != aktiv) Abschliessen();
            aktiv = t;
            zieht = t != null;
            TextElement text = t as TextElement;
            if (text != null)
            {
                text.SetzeMarke(e.Location);
                // Text einer Sprechblase: sie wächst wieder mit
                foreach (Element u in elemente)
                {
                    FormElement b = u as FormElement;
                    if (b != null && b.Art == Werkzeug.Sprechblase && b.Feld.Contains(text.Ort)) rahmen = b;
                }
            }
            FormElement form = t as FormElement;
            if (form != null && !(form is UnschaerfeElement))
                foreach (Element u in elemente)
                {
                    TextElement innen = u as TextElement;
                    if (innen != null && form.Feld.Contains(innen.Ort)) mit.Add(innen);
                }
        }
        else
        {
            Abschliessen();
            aktiv = Neues(e.Location);
            aktiv.Stil = stil.Kopie();
            // Text auf einer gefüllten Form bekommt eine lesbare Farbe
            if (aktiv is TextElement)
            {
                foreach (Element u in elemente)
                    if (u is FormElement && u.Stil.Gefuellt && u.Trifft(e.Location)) Textfarbe((FormElement)u, aktiv.Stil);
            }
            elemente.Add(aktiv);
            neu = !(aktiv is TextElement);
        }
        Anzeigen();
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        bool umschalt = (ModifierKeys & Keys.Shift) != 0;
        if ((e.Button & MouseButtons.Left) != 0 && aktiv != null)
        {
            FreihandElement f = aktiv as FreihandElement;
            FormElement x = aktiv as FormElement;
            LinienElement l = aktiv as LinienElement;
            if (griff >= 0) Griffziel.ZieheGriff(griff, e.Location, umschalt);
            else if (neu && f != null) f.Punkte.Add(e.Location);
            else if (neu && l != null) l.ZieheGriff(1, e.Location, umschalt);
            else if (neu && x != null && x.Art == Werkzeug.Sprechblase)
                Standardkasten(x, e.Location);
            else if (neu && x != null)
            {
                Point p = e.Location;
                if (umschalt)
                {
                    int s = Math.Max(Math.Abs(p.X - x.A.X), Math.Abs(p.Y - x.A.Y));
                    p = new Point(x.A.X + (p.X < x.A.X ? -s : s), x.A.Y + (p.Y < x.A.Y ? -s : s));
                }
                x.B = p;
            }
            else if (zieht)
            {
                aktiv.Verschieben(e.X - letzte.X, e.Y - letzte.Y);
                foreach (TextElement m in mit) m.Verschieben(e.X - letzte.X, e.Y - letzte.Y);
            }
            letzte = e.Location;
            Invalidate();
        }
        else if (e.Button == MouseButtons.None)
        {
            if (GriffBei(e.Location) >= 0) Cursor = Cursors.Hand;
            else if (Greift(Treffer(e.Location))) Cursor = Cursors.SizeAll;
            else Cursor = Zeiger();
        }
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        if (e.Button != MouseButtons.Left) return;
        // Ein bloßer Klick ohne Ziehen erzeugt keine Form
        FormElement x = aktiv as FormElement;
        LinienElement l = aktiv as LinienElement;
        if (neu && x != null && x.Art == Werkzeug.Haken && (x.Feld.Width < 6 || x.Feld.Height < 6))
        {
            x.B = new Point(x.A.X + 24, x.A.Y + 20);
            x.A = new Point(x.A.X - 24, x.A.Y - 20);
        }
        if (neu && x != null && x.Art == Werkzeug.Sprechblase)
        {
            if (Math.Abs(e.X - x.Spitze.X) + Math.Abs(e.Y - x.Spitze.Y) < 8) Loeschen(); // bloßer Klick
            else Beschrifte(x);
        }
        else if (neu && ((x != null && (x.Feld.Width < 6 || x.Feld.Height < 6)) ||
                    (l != null && Math.Abs(l.A.X - l.B.X) + Math.Abs(l.A.Y - l.B.Y) < 8))) Loeschen();
        griff = -1;
        zieht = neu = false;
        Invalidate();
    }

    // Neue Sprechblase: gleich darin schreiben
    void Beschrifte(FormElement blase)
    {
        TextElement t = new TextElement();
        t.Stil = stil.Kopie();
        if (blase.Stil.Gefuellt) Textfarbe(blase, t.Stil);
        t.Ort = new Point((int)blase.Feld.X + 10, (int)blase.Feld.Y + 8);
        elemente.Add(t);
        rahmen = blase;
        aktiv = t;
        marke = true;
        Anzeigen();
    }

    // Die Sprechblase wächst mit ihrem Text
    void Anpassen()
    {
        TextElement t = aktiv as TextElement;
        if (rahmen == null || t == null) return;
        RectangleF feld = rahmen.Feld, text = t.Ausdehnung();
        int rechts = (int)Math.Max(feld.Right, text.Right + 14);
        int unten = (int)Math.Max(feld.Bottom, text.Bottom + 12);
        if (rahmen.Spitze.Y > feld.Bottom) rahmen.Spitze.Y += unten - (int)feld.Bottom;
        rahmen.A = new Point((int)feld.X, (int)feld.Y);
        rahmen.B = new Point(rechts, unten);
    }

    protected override void OnMouseWheel(MouseEventArgs e)
    {
        int r = e.Delta > 0 ? 1 : -1;
        bool text = aktiv is TextElement || (aktiv == null && werkzeug == Werkzeug.Text);
        if (text) Aendern(delegate(Stil s) { s.Groesse = Math.Max(12, Math.Min(200, s.Groesse + 4 * r)); });
        else Aendern(delegate(Stil s) { s.Strich = Math.Max(1, Math.Min(40, s.Strich + r)); });
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        TextElement t = aktiv as TextElement;
        // Marken ausblenden, bevor Win+Umschalt+S aufnimmt
        if (e.KeyCode == Keys.LWin || e.KeyCode == Keys.RWin) { marke = false; Refresh(); }
        else if (e.KeyCode == Keys.Escape) { if (aktiv != null) { Abschliessen(); Anzeigen(); } else Close(); }
        else if (e.KeyCode == Keys.Delete)
        {
            // Beim Schreiben löscht Entf das Zeichen rechts, beim Auswählen das ganze Element
            if (t != null && werkzeug != Werkzeug.Auswahl) { t.Vorwaerts(); marke = true; Invalidate(); }
            else Loeschen();
        }
        else if (e.Control && e.KeyCode == Keys.Z) Zurueck();
        else if (e.Control && e.KeyCode == Keys.V && t != null && Clipboard.ContainsText())
        {
            t.Einfuegen(Clipboard.GetText().Replace("\r", ""));
            Anpassen();
            Invalidate();
        }
    }

    protected override void OnKeyPress(KeyPressEventArgs e)
    {
        if (palette != null) palette.FokusWeg();
        TextElement t = aktiv as TextElement;
        if (t == null)
        {
            // Einzeltasten wirken nur, wenn kein Text offen ist
            char c = char.ToLowerInvariant(e.KeyChar);
            if (c == 'm') Waehle(Werkzeug.Auswahl);
            else if (c == 't') Waehle(Werkzeug.Text);
            else if (c == 'b') Waehle(Werkzeug.Unschaerfe);
            else if (c == 'f') FuellungUmschalten();
            else if (c >= '1' && c <= '7') SetzeFarbe(Farben[c - '1']);
            return;
        }
        marke = true;
        if (e.KeyChar == '\b')
        {
            t.Rueckwaerts();
        }
        else if (e.KeyChar == '\r') t.Einfuegen("\n");
        else if (!char.IsControl(e.KeyChar)) t.Einfuegen(e.KeyChar.ToString());
        Anpassen();
        Invalidate();
    }

    protected override bool ProcessCmdKey(ref Message msg, Keys taste)
    {
        Keys k = taste & Keys.KeyCode, mod = taste & Keys.Modifiers;
        int ziffer = k >= Keys.D1 && k <= Keys.D9 ? k - Keys.D1 : -1;

        TextElement offen = aktiv as TextElement;
        if (offen != null && mod == Keys.None &&
            (k == Keys.Left || k == Keys.Right || k == Keys.Up || k == Keys.Down || k == Keys.Home || k == Keys.End))
        {
            offen.Bewege(k);
            marke = true;
            Invalidate();
            return true;
        }
        if (mod == Keys.Alt && k == Keys.B) { Waehle(Werkzeug.Unschaerfe); return true; }
        if (mod == Keys.Alt && k == Keys.F) { FuellungUmschalten(); return true; }
        // Alt+Nr: obere Werkzeugreihe, Strg+Nr: untere, Strg+Umschalt+Nr: Farbe (auch beim Tippen)
        if (mod == Keys.Alt && ziffer >= 0 && ziffer < 6) { Waehle((Werkzeug)ziffer); return true; }
        if (mod == Keys.Control && ziffer >= 0 && ziffer < 6) { Waehle((Werkzeug)(6 + ziffer)); return true; }
        if (mod == (Keys.Control | Keys.Shift) && ziffer >= 0 && ziffer < Farben.Length) { SetzeFarbe(Farben[ziffer]); return true; }
        if (palette != null)
        {
            if (k == Keys.Tab && (mod == Keys.None || mod == Keys.Shift)) { PaletteZeigen(); palette.Weiter(mod == Keys.Shift ? -1 : 1); return true; }
            if (palette.Visible && palette.HatFokus && mod == Keys.None)
            {
                if (k == Keys.Enter || k == Keys.Space) { palette.Ausloesen(); return true; }
                if (k == Keys.Escape) { palette.FokusWeg(); return true; }
            }
        }
        return base.ProcessCmdKey(ref msg, taste);
    }

    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        AddClipboardFormatListener(Handle);
        palette = new Palette(this);
        Platziere(System.Windows.Forms.Cursor.Position);
        palette.Show(this);
        leiste = new Leiste(this);
        Rectangle oben = Screen.PrimaryScreen.WorkingArea;
        leiste.Location = new Point(oben.X + (oben.Width - leiste.Width) / 2, oben.Y);
        leiste.Show(this);
        Anzeigen();
        Activate();
    }

    // Stellt die Palette neben den Punkt, ohne den Bildschirm zu verlassen
    void Platziere(Point bildschirm)
    {
        Rectangle a = Screen.FromPoint(bildschirm).WorkingArea;
        int x = bildschirm.X - palette.Width - 60;
        if (x < a.Left) x = bildschirm.X + 400;
        int y = bildschirm.Y - palette.Height / 2;
        palette.Location = new Point(Math.Max(a.Left, Math.Min(x, a.Right - palette.Width)),
            Math.Max(a.Top, Math.Min(y, a.Bottom - palette.Height)));
    }

    // Sobald die Aufnahme in der Zwischenablage liegt, beendet sich das Tool
    protected override void WndProc(ref Message m)
    {
        base.WndProc(ref m);
        if (m.Msg != 0x031D) return; // WM_CLIPBOARDUPDATE
        bool istBild = false;
        try { istBild = Clipboard.ContainsImage(); } catch (ExternalException) { }
        if (!istBild) return;
        System.Windows.Forms.Timer t = new System.Windows.Forms.Timer();
        t.Interval = 400;
        t.Tick += delegate { t.Stop(); Close(); };
        t.Start();
    }

    protected override void OnActivated(EventArgs e) { base.OnActivated(e); marke = true; Invalidate(); }
    protected override void OnDeactivate(EventArgs e) { base.OnDeactivate(e); marke = false; Refresh(); }

    void Malen(Graphics g)
    {
        g.DrawImageUnscaled(bild, 0, 0);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        foreach (Element el in elemente) if (el is UnschaerfeElement) el.Zeichnen(g, marke && el == aktiv);
        foreach (Element el in elemente) if (!(el is UnschaerfeElement)) el.Zeichnen(g, marke && el == aktiv);
        if (marke && Griffziel != null)
            foreach (PointF p in Griffziel.Griffe())
            {
                g.FillEllipse(Brushes.Yellow, p.X - 6, p.Y - 6, 12, 12);
                g.DrawEllipse(Pens.Black, p.X - 6, p.Y - 6, 12, 12);
            }
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        Malen(e.Graphics);
    }

    // ---------- Prüfmodus: Mausaktionen ohne sichtbares Fenster nachspielen ----------
    void Ziehe(Point von, Point bis)
    {
        OnMouseDown(new MouseEventArgs(MouseButtons.Left, 1, von.X, von.Y, 0));
        for (int i = 1; i <= 10; i++)
            OnMouseMove(new MouseEventArgs(MouseButtons.Left, 0, von.X + (bis.X - von.X) * i / 10, von.Y + (bis.Y - von.Y) * i / 10, 0));
        OnMouseUp(new MouseEventArgs(MouseButtons.Left, 1, bis.X, bis.Y, 0));
    }

    void Tippe(string s) { foreach (char c in s) OnKeyPress(new KeyPressEventArgs(c)); }

    // Zählt Textpixel (oder dunkle Schattenpixel) eines Probetextes auf hellem Grund
    static int Zaehle(int staerke, bool mitSchatten, bool dunkle)
    {
        TextElement t = new TextElement();
        t.Stil = new Stil();
        t.Stil.TextStaerke = staerke;
        t.Stil.Schatten = mitSchatten;
        t.Text = "Probe";
        t.Ort = new Point(10, 10);
        int n = 0;
        using (Bitmap b = new Bitmap(200, 80))
        using (Graphics g = Graphics.FromImage(b))
        {
            g.Clear(Color.White);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            t.Zeichnen(g, false);
            for (int x = 0; x < b.Width; x++)
                for (int y = 0; y < b.Height; y++)
                {
                    Color c = b.GetPixel(x, y);
                    if (dunkle ? c.R < 90 : c.B < 120 && c.R > 180) n++;
                }
        }
        return n;
    }

    // Größter Helligkeitsunterschied in der Mitte eines verwischten Streifenmusters
    static float Kontrast()
    {
        using (Bitmap q = new Bitmap(200, 100))
        using (Bitmap ziel = new Bitmap(200, 100))
        {
            using (Graphics g = Graphics.FromImage(q))
            {
                g.Clear(Color.White);
                for (int x = 0; x < 200; x += 4) g.FillRectangle(Brushes.Black, x, 0, 2, 100);
            }
            UnschaerfeElement u = new UnschaerfeElement();
            u.Stil = new Stil();
            u.Quelle = q;
            u.Art = Werkzeug.Unschaerfe;
            u.B = new Point(200, 100);
            using (Graphics g = Graphics.FromImage(ziel)) u.Zeichnen(g, false);
            float min = 1, max = 0;
            for (int x = 40; x < 160; x++)
            {
                float v = ziel.GetPixel(x, 50).GetBrightness();
                min = Math.Min(min, v);
                max = Math.Max(max, v);
            }
            return max - min;
        }
    }

    static bool Markenprobe()
    {
        TextElement t = new TextElement();
        t.Stil = new Stil();
        t.Ort = new Point(10, 10);
        t.Einfuegen("Hallo Welt\nzweite");
        // Klick ganz links, ganz rechts und zwischen zwei Zeichen
        t.SetzeMarke(new Point(0, 30));
        bool links = t.Marke == 0;
        t.SetzeMarke(new Point(900, 30));
        bool rechts = t.Marke == 10;
        t.Marke = 5;
        t.Einfuegen(",");
        t.Rueckwaerts();
        t.Vorwaerts();
        t.Einfuegen("-");
        bool mitte = t.Text == "Hallo-Welt\nzweite";
        t.Bewege(Keys.Home);
        bool anfang = t.Marke == 0;
        t.Bewege(Keys.Down);
        t.Bewege(Keys.End);
        bool unten = t.Marke == t.Text.Length;
        return links && rechts && mitte && anfang && unten;
    }

    // Beispielbild für die Beschreibung: gezeichnet auf ein erfundenes Fenster
    public void Beispiel(string datei)
    {
        Waehle(Werkzeug.Unschaerfe); Ziehe(new Point(300, 168), new Point(550, 200));
        Waehle(Werkzeug.Rund); SetzeFarbe(Farben[0]); Ziehe(new Point(616, 370), new Point(792, 430));
        Waehle(Werkzeug.Sprechblase); SetzeFarbe(Farben[4]); Aendern(delegate(Stil s) { s.Gefuellt = true; });
        Ziehe(new Point(630, 368), new Point(610, 262));
        Tippe("Hier speichern");
        Waehle(Werkzeug.Pfeil); Aendern(delegate(Stil s) { s.Gefuellt = false; }); SetzeFarbe(Farben[1]);
        Ziehe(new Point(640, 150), new Point(562, 180));
        Waehle(Werkzeug.Text); Aendern(delegate(Stil s) { s.Groesse = 28; });
        Ziehe(new Point(580, 128), new Point(580, 128)); Tippe("unkenntlich gemacht");
        Waehle(Werkzeug.Haken); SetzeFarbe(Farben[3]); Ziehe(new Point(450, 243), new Point(450, 243));
        Abschliessen();
        marke = false;
        using (Bitmap b = new Bitmap(bild.Width, bild.Height))
        using (Graphics g = Graphics.FromImage(b))
        {
            Malen(g);
            b.Save(datei, ImageFormat.Png);
        }
    }

    public void Probe(string datei, string protokoll)
    {
        List<string> log = new List<string>();
        Waehle(Werkzeug.Rechteck); Ziehe(new Point(30, 30), new Point(230, 150));
        Waehle(Werkzeug.Rund); Ziehe(new Point(260, 30), new Point(460, 150));
        Waehle(Werkzeug.Ellipse); SetzeFarbe(Farben[4]); Ziehe(new Point(490, 30), new Point(690, 150));
        Waehle(Werkzeug.Wolke); SetzeFarbe(Farben[3]); Ziehe(new Point(720, 20), new Point(980, 170));
        Waehle(Werkzeug.Sprechblase); SetzeFarbe(Farben[1]); Aendern(delegate(Stil s) { s.Gefuellt = true; });
        Ziehe(new Point(70, 350), new Point(210, 240));
        FormElement geste = (FormElement)elemente[elemente.Count - 2];
        log.Add("Sprechblase: Spitze am Klickpunkt, Kasten an der Loslassstelle: " +
            (geste.Spitze == new Point(70, 350) && geste.Feld == new RectangleF(120, 200, 180, 80)));
        Tippe("In der Blase, die mitwächst mt123");
        Waehle(Werkzeug.Linie); Aendern(delegate(Stil s) { s.Gefuellt = false; }); SetzeFarbe(Farben[0]); Ziehe(new Point(420, 210), new Point(620, 240));
        Waehle(Werkzeug.Pfeil); Ziehe(new Point(420, 260), new Point(620, 300));
        Waehle(Werkzeug.Doppelpfeil); Ziehe(new Point(420, 320), new Point(620, 370));
        Waehle(Werkzeug.Freihand); SetzeFarbe(Farben[2]);
        OnMouseDown(new MouseEventArgs(MouseButtons.Left, 1, 660, 280, 0));
        for (int i = 0; i <= 60; i++) OnMouseMove(new MouseEventArgs(MouseButtons.Left, 0, 660 + i * 5, 280 + (int)(Math.Sin(i / 6.0) * 40), 0));
        OnMouseUp(new MouseEventArgs(MouseButtons.Left, 1, 960, 280, 0));
        Waehle(Werkzeug.Text); SetzeFarbe(Farben[5]);
        for (int i = 0; i < Palette.Schriften.Length; i++)
        {
            string name = Palette.Schriften[i];
            Aendern(delegate(Stil s) { s.Schrift = name; s.Groesse = 28; s.Kursiv = false; s.Fett = false; });
            Ziehe(new Point(20 + i * 165, 420), new Point(20 + i * 165, 420));
            Tippe("Abc äöü");
            Abschliessen();
            Aendern(delegate(Stil s) { s.Fett = true; s.Kursiv = true; });
            Ziehe(new Point(20 + i * 165, 480), new Point(20 + i * 165, 480));
            Tippe("F+K");
            Abschliessen();
        }

        int n = elemente.Count;
        TextElement innenText = null;
        FormElement blase = null;
        foreach (Element u in elemente)
        {
            if (innenText == null && u is TextElement) innenText = (TextElement)u;
            if (u is FormElement && ((FormElement)u).Art == Werkzeug.Sprechblase) blase = (FormElement)u;
        }
        log.Add("Schrift in roter Füllung ist weiß: " + (innenText.Stil.Farbe == Color.White));
        log.Add("Sprechblase öffnet sofort den Text: " + (innenText.Text == "In der Blase, die mitwächst mt123"));
        log.Add("Blase wächst mit dem Text: " + (blase.Feld.Right > 300));
        Point vorher = innenText.Ort;
        Waehle(Werkzeug.Auswahl); Ziehe(new Point(200, 280), new Point(200, 285));
        log.Add("Blase nimmt ihren Text mit: " + (innenText.Ort.Y == vorher.Y + 5));
        Abschliessen();
        Waehle(Werkzeug.Rechteck); Ziehe(new Point(500, 500), new Point(501, 501));
        log.Add("bloßer Klick erzeugt nichts: " + (elemente.Count == n));
        Waehle(Werkzeug.Auswahl);
        FormElement r = (FormElement)elemente[0];
        Ziehe(new Point(30, 90), new Point(30, 100));
        log.Add("Rechteck am Rand verschoben: " + (r.A.Y == 40));
        Ziehe(new Point((int)r.Feld.Right, (int)r.Feld.Bottom), new Point(240, 180));
        log.Add("Größe am Griff geändert: " + (r.Feld.Right == 240 && r.Feld.Bottom == 180));
        SetzeFarbe(Farben[4]);
        log.Add("Farbe am markierten Element: " + (r.Stil.Farbe == Farben[4]));

        Abschliessen();
        Tippe("t"); bool textTaste = werkzeug == Werkzeug.Text;
        Tippe("m"); log.Add("Tasten T und M: " + (textTaste && werkzeug == Werkzeug.Auswahl));
        Tippe("3"); log.Add("Zifferntaste wählt Farbe: " + (stil.Farbe == Farben[2]));
        Message msg = new Message();
        ProcessCmdKey(ref msg, Keys.Alt | Keys.D3);
        bool oben = werkzeug == Werkzeug.Rechteck;
        ProcessCmdKey(ref msg, Keys.Control | Keys.D6);
        log.Add("Alt+Nr obere, Strg+Nr untere Reihe: " + (oben && werkzeug == Werkzeug.Haken));
        bool gefuellt = Aktuell.Gefuellt;
        Tippe("f"); bool fTaste = Aktuell.Gefuellt != gefuellt;
        ProcessCmdKey(ref msg, Keys.Alt | Keys.F);
        log.Add("F und Alt+F schalten die Füllung: " + (fTaste && Aktuell.Gefuellt == gefuellt));
        ProcessCmdKey(ref msg, Keys.Control | Keys.Shift | Keys.D4);
        log.Add("Strg+Umschalt+Nr wählt Farbe: " + (stil.Farbe == Farben[3]));
        Ziehe(new Point(700, 360), new Point(700, 360));
        FormElement haken = (FormElement)elemente[elemente.Count - 1];
        log.Add("Klick setzt Häkchen: " + (haken.Art == Werkzeug.Haken && haken.Feld.Width == 48));
        Waehle(Werkzeug.Haken); Ziehe(new Point(770, 330), new Point(860, 400));
        Abschliessen();
        n = elemente.Count;
        Waehle(Werkzeug.Auswahl);
        Ziehe(new Point((int)r.Feld.X, (int)r.Feld.Y + 60), new Point((int)r.Feld.X, (int)r.Feld.Y + 60));

        int duenn = Zaehle(1, false, false), dick = Zaehle(6, false, false);
        log.Add("Stärke wirkt auch ohne Schatten je Schritt: " + (Zaehle(3, false, false) > Zaehle(1, false, false) * 1.1));
        log.Add("Linienstärke verdickt den Text: " + (dick > duenn * 1.2));
        log.Add("Schatten ein/aus wirkt: " + (Zaehle(1, true, true) > 0 && Zaehle(1, false, true) == 0));

        float rest = Kontrast();
        log.Add("Unschärfe löscht feine Streifen: " + (rest < 0.15f) + " (Restkontrast " + rest.ToString("0.00") + ")");
        Tippe("b"); log.Add("Taste B wählt Unschärfe: " + (werkzeug == Werkzeug.Unschaerfe));
        // im Testbild einen Teil der Schriftproben verwischen
        Ziehe(new Point(10, 405), new Point(180, 510));
        Abschliessen();
        Waehle(Werkzeug.Auswahl);
        Ziehe(new Point((int)r.Feld.X, (int)r.Feld.Y + 60), new Point((int)r.Feld.X, (int)r.Feld.Y + 60));
        n = elemente.Count;

        log.Add("Bearbeiten mitten im Text: " + Markenprobe());

        marke = true;
        using (Bitmap b = new Bitmap(bild.Width, bild.Height))
        using (Graphics g = Graphics.FromImage(b))
        {
            Malen(g);
            b.Save(datei, ImageFormat.Png);
        }
        OnKeyDown(new KeyEventArgs(Keys.Delete));
        log.Add("Entf löscht: " + (elemente.Count == n - 1));
        System.IO.File.WriteAllLines(protokoll, log.ToArray());
    }
}

static class Programm
{
    [DllImport("user32.dll")]
    static extern bool SetProcessDpiAwarenessContext(IntPtr kontext);

    [STAThread]
    static void Main(string[] args)
    {
        SetProcessDpiAwarenessContext(new IntPtr(-4)); // echte Pixel auf allen Monitoren
        Application.EnableVisualStyles();

        if (args.Length == 2 && args[0] == "--test") { Testlauf(args[1]); return; }

        bool neu;
        using (Mutex m = new Mutex(true, "snipping-buddy", out neu))
        {
            if (!neu) return;
            Thread.Sleep(350); // Klick-Effekte der Taskleiste abklingen lassen
            Rectangle flaeche = SystemInformation.VirtualScreen;
            Bitmap b = new Bitmap(flaeche.Width, flaeche.Height, PixelFormat.Format32bppPArgb);
            using (Graphics g = Graphics.FromImage(b))
                g.CopyFromScreen(flaeche.Location, Point.Empty, flaeche.Size);
            Application.Run(new Fenster(b, flaeche));
        }
    }

    static void Beispielbilder(string ordner)
    {
        Bitmap grund = new Bitmap(880, 480);
        using (Graphics g = Graphics.FromImage(grund))
        using (Font t = new Font("Segoe UI", 18, GraphicsUnit.Pixel))
        using (Font k = new Font("Segoe UI", 24, FontStyle.Bold, GraphicsUnit.Pixel))
        {
            g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
            g.Clear(Color.FromArgb(36, 39, 46));
            g.FillRectangle(Brushes.WhiteSmoke, 40, 40, 800, 410);
            g.FillRectangle(Brushes.Gainsboro, 40, 40, 800, 48);
            g.DrawString("Beispiel: Konto-Einstellungen", t, Brushes.Black, 56, 52);
            string[,] zeilen = { { "Benutzer", "Erika Muster" }, { "E-Mail", "erika.muster@example.com" }, { "Benachrichtigungen", "eingeschaltet" } };
            for (int i = 0; i < 3; i++)
            {
                g.DrawString(zeilen[i, 0], k, Brushes.DimGray, 70, 108 + i * 60);
                g.DrawString(zeilen[i, 1], t, Brushes.Black, 310, 170 + (i - 1) * 60 + (i == 0 ? 0 : 0));
            }
            g.FillRectangle(Brushes.SteelBlue, 630, 380, 148, 40);
            g.DrawString("Speichern", t, Brushes.White, 662, 387);
        }
        using (Fenster f = new Fenster(grund, new Rectangle(0, 0, 880, 480))) f.Beispiel(ordner + "\\beispiel.png");
        using (Palette p = new Palette(null))
        {
            p.Zeige(Werkzeug.Text, new Stil(), false);
            p.Location = new Point(-4000, -4000);
            p.Show();
            Application.DoEvents();
            using (Bitmap b = new Bitmap(p.Width, p.Height))
            {
                p.DrawToBitmap(b, new Rectangle(0, 0, p.Width, p.Height));
                b.Save(ordner + "\\palette-doku.png", ImageFormat.Png);
            }
        }
    }

    // Schreibt Testbilder in den angegebenen Ordner
    static void Testlauf(string ordner)
    {
        try
        {
            Beispielbilder(ordner);
            Bitmap grund = new Bitmap(1000, 530);
            using (Graphics g = Graphics.FromImage(grund)) g.Clear(Color.FromArgb(70, 76, 86));
            using (Fenster f = new Fenster(grund, new Rectangle(0, 0, 1000, 530)))
                f.Probe(ordner + "\\formen.png", ordner + "\\protokoll.txt");
            // Kürzel in eine Probe-Verknüpfung schreiben und zurücklesen
            string probe = ordner + "\\probe.lnk";
            string wert = Kuerzel.AusTasten(Keys.S, true, true, false);
            Kuerzel.Speichere(probe, wert);
            string gelesen = Kuerzel.Lies(probe);
            Kuerzel.Speichere(probe, "");
            System.IO.File.AppendAllText(ordner + "\\protokoll.txt",
                "Kürzel gespeichert und gelesen: " + (gelesen == "Alt+Ctrl+S" || gelesen == "Ctrl+Alt+S") + " (" + gelesen + ")\r\n" +
                "Kürzel entfernt: " + (Kuerzel.Lies(probe) == "") + "\r\n" +
                "AltGr-Kombination abgelehnt: " + (Kuerzel.AusTasten(Keys.Q, true, true, false) == null) + "\r\n" +
                "Buchstabe allein abgelehnt: " + (Kuerzel.AusTasten(Keys.S, false, false, false) == null) + "\r\n");
            System.IO.File.Delete(probe);
            using (KuerzelDialog d = new KuerzelDialog("Ctrl+Alt+S"))
            {
                d.StartPosition = FormStartPosition.Manual;
                d.Location = new Point(-4000, -4000);
                d.Show();
                Application.DoEvents();
                using (Bitmap b = new Bitmap(d.Width, d.Height))
                {
                    d.DrawToBitmap(b, new Rectangle(0, 0, d.Width, d.Height));
                    b.Save(ordner + "\\dialog.png", ImageFormat.Png);
                }
            }
            using (Leiste l = new Leiste(null))
            {
                l.Location = new Point(-4000, -4000);
                l.Show();
                Application.DoEvents();
                using (Bitmap b = new Bitmap(l.Width, l.Height))
                {
                    l.DrawToBitmap(b, new Rectangle(0, 0, l.Width, l.Height));
                    b.Save(ordner + "\\leiste.png", ImageFormat.Png);
                }
            }
            using (Palette x = new Palette(null))
            {
                x.Location = new Point(-4000, -4000);
                x.Show();
                x.Close();
                System.IO.File.AppendAllText(ordner + "\\protokoll.txt",
                    "Palette schließen blendet nur aus: " + (!x.IsDisposed && !x.Visible) + "\r\n");
            }
            using (Palette p = new Palette(null))
            {
                p.Zeige(Werkzeug.Sprechblase, new Stil(), false);
                p.Weiter(1);
                p.Weiter(1);
                p.Location = new Point(-4000, -4000);
                p.Show();
                Application.DoEvents();
                using (Bitmap b = new Bitmap(p.Width, p.Height))
                {
                    p.DrawToBitmap(b, new Rectangle(0, 0, p.Width, p.Height));
                    b.Save(ordner + "\\palette.png", ImageFormat.Png);
                }
            }
        }
        catch (Exception e) { System.IO.File.WriteAllText(ordner + "\\fehler.txt", e.ToString()); }
    }
}
