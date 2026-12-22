using vibeRacingOverlays.App.Rendering;

namespace vibeRacingOverlays.App.Panels
{
    /// <summary>A column of a table: its width follows from the widest content and its title.</summary>
    public sealed class Column
    {
        public string Key;
        public string Title = "";
        public Align Align = Align.Right;
        /// <summary>Width of the widest content at a size.</summary>
        public Func<Metrics, float> Width;
        /// <summary>The key figure of the widget: Focus makes it stand out.</summary>
        public bool IsKey;
        /// <summary>The name: gets a part of the width that is left over.</summary>
        public bool IsName;
        /// <summary>The format chosen in the settings.</summary>
        public string Format;

        internal float X, W;   // place in the panel, set by Table.Place
    }

    /// <summary>The columns of a widget and how one cell is drawn. Its titles and rows are blocks (below).</summary>
    public sealed class Table
    {
        public readonly List<Column> Columns = new List<Column>();
        public bool ShowTitles;
        /// <summary>Draws one cell: the column, the row's item, the box and whether it is your own row.</summary>
        public Action<Pen, Column, object, float, float, float, float, bool> Cell;

        float ColumnWidth(Metrics m, Column c)
        {
            float w = c.Width(m);
            if (ShowTitles && c.Title.Length > 0) w = Math.Max(w, m.Width(c.Title, m.S.TitleSize, false));
            return (float)Math.Ceiling(w);
        }

        public float Need(Metrics m)
        {
            float w = 2 * m.Pad + m.Gap * Math.Max(0, Columns.Count - 1);
            foreach (var c in Columns) w += ColumnWidth(m, c);
            return w;
        }

        /// <summary>
        /// Places the columns in this width. What is left over goes between the columns (class and position stay together)
        /// and a part of it to the name.
        /// </summary>
        public void Place(Metrics m, float width)
        {
            float over = Math.Max(0, width - Need(m)), weights = 0;
            for (int i = 0; i < Columns.Count - 1; i++) weights += Weight(Columns[i]);
            float between = !Columns.Any(c => c.IsName) ? 1 : Columns.Count > 3 ? 0.78f : 0.5f;
            if (weights <= 0) { between = 0; weights = 1; }
            float x = m.Pad;
            for (int i = 0; i < Columns.Count; i++)
            {
                var c = Columns[i];
                float w = ColumnWidth(m, c) + (c.IsName ? over * (1 - between) : 0);
                c.X = Metrics.Round(x);
                c.W = Metrics.Round(w);
                x += w + m.Gap + over * between * Weight(c) / weights;
            }
        }

        static float Weight(Column c) { return c.Key == "classbar" ? 0.12f : c.Key == "pos" ? 0.5f : 1; }

        /// <summary>Focus: a light track behind the key figure, from the titles to the last row.</summary>
        internal void KeyTrack(Pen p, float x, float y, float w, float h)
        {
            if (p.S.KeyBg == 0) return;
            float edge = p.M.Of(0.3f);
            foreach (var c in Columns)
                if (c.IsKey) { float a = Math.Max(0, c.X - edge); p.Rect(x + a, y, Math.Min(w, c.X + c.W + edge) - a, h, p.S.KeyBg); }
        }
    }

    /// <summary>The column titles.</summary>
    public sealed class TitlesBlock : Block
    {
        readonly Table t;
        public TitlesBlock(Table t) { this.t = t; t.ShowTitles = true; Grow = 0.6f; }

        public override float NeedWidth(Metrics m) { return t.Need(m); }
        public override float NeedHeight(Metrics m) { return m.Titles; }

        public override void Draw(Pen p, float x, float y, float w, float h)
        {
            t.Place(p.M, w);
            t.KeyTrack(p, x, y, w, h);
            foreach (var c in t.Columns) p.Text(x + c.X, y, c.W, h, c.Title, p.S.Label, c.Align, p.S.TitleSize, false);
        }
    }

    /// <summary>A row of the table; without an item it is an empty place (a car that isn't there in the Relative).</summary>
    public sealed class RowBlock : Block
    {
        readonly Table t;
        readonly object item;
        readonly bool me, last;
        readonly int index;

        /// <param name="index">Place in its group, for the striped rows.</param>
        /// <param name="last">Last of its group: no line below it.</param>
        public RowBlock(Table t, object item, int index, bool last = false, bool me = false)
        {
            this.t = t; this.item = item; this.index = index; this.last = last; this.me = me;
        }

        public override float NeedWidth(Metrics m) { return t.Need(m); }
        public override float NeedHeight(Metrics m) { return m.Row; }

        public override void Draw(Pen p, float x, float y, float w, float h)
        {
            var s = p.S;
            t.Place(p.M, w);
            if (me)
            {
                p.Rect(x, y, w, h, s.MeBg);
                if (s.MeBar != 0) p.Rect(x, y, Math.Max(2, Metrics.Round(4 * p.M.Px)), h, s.MeBar);
            }
            else if (index % 2 == 1 && s.Zebra != 0) p.Rect(x, y, w, h, s.Zebra);
            t.KeyTrack(p, x, y, w, h);
            if (me && s.MeFrame != 0)
            {
                float b = Math.Max(1, Metrics.Round(2 * p.M.Px));
                p.Rect(x, y, w, b, s.MeFrame);
                p.Rect(x, y + h - b, w, b, s.MeFrame);
                p.Rect(x, y + b, b, h - 2 * b, s.MeFrame);
                p.Rect(x + w - b, y + b, b, h - 2 * b, s.MeFrame);
            }
            if (s.RowLines && !me && !last) p.Rect(x + p.M.Pad, y + h - 1, w - 2 * p.M.Pad, 1, s.Soft);
            if (item == null) return;
            foreach (var c in t.Columns) t.Cell(p, c, item, x + c.X, y, c.W, h, me);
        }
    }
}
