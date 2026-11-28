using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using ImageMap4;

namespace ImageMap.WinForms
{
    public sealed class PreviewForm : Form
    {
        private readonly IReadOnlyList<Map> _maps;
        private readonly PreviewBox _preview = new();
        private readonly List<ThumbnailBox> _thumbs = new();
        private readonly Panel? _thumbScroll;
        private int _index;

        public PreviewForm(Map map) : this(new[] { map })
        {
        }

        public PreviewForm(IReadOnlyList<Map> maps, int startIndex = 0)
        {
            if (maps.Count == 0)
                throw new ArgumentException("At least one map is required.", nameof(maps));
            _maps = maps;
            _index = Math.Max(0, Math.Min(startIndex, maps.Count - 1));

            AppIcon.Apply(this);
            Width = 600;
            Height = maps.Count > 1 ? 720 : 600;
            MinimumSize = new Size(360, maps.Count > 1 ? 420 : 240);
            StartPosition = FormStartPosition.CenterParent;
            Font = new Font("Segoe UI", 10f);
            BackColor = Color.LightGray;
            KeyPreview = true;

            var root = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 3
            };
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));

            _preview.Dock = DockStyle.Fill;
            _preview.Margin = new Padding(10);
            root.Controls.Add(_preview, 0, 0);

            if (maps.Count > 1)
            {
                var nav = new TableLayoutPanel
                {
                    Dock = DockStyle.Fill,
                    ColumnCount = 3,
                    AutoSize = true,
                    BackColor = Color.DimGray,
                    Padding = new Padding(4, 4, 4, 4),
                    Margin = new Padding(0)
                };
                nav.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
                nav.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
                nav.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
                nav.Controls.Add(NavButton("‹", () => Step(-1)), 0, 0);
                _thumbScroll = new Panel
                {
                    Dock = DockStyle.Fill,
                    AutoScroll = true,
                    Height = 96,
                    Margin = new Padding(4, 0, 4, 0),
                    BackColor = Color.DimGray
                };
                var strip = new FlowLayoutPanel
                {
                    AutoSize = true,
                    AutoSizeMode = AutoSizeMode.GrowAndShrink,
                    WrapContents = false,
                    FlowDirection = FlowDirection.LeftToRight,
                    Padding = new Padding(4, 6, 4, 6),
                    Margin = new Padding(0),
                    BackColor = Color.DimGray
                };
                for (int i = 0; i < maps.Count; i++)
                {
                    int index = i;
                    var thumb = new ThumbnailBox(maps[i]);
                    thumb.Click += (_, _) => ShowMap(index);
                    _thumbs.Add(thumb);
                    strip.Controls.Add(thumb);
                }
                _thumbScroll.Controls.Add(strip);
                nav.Controls.Add(_thumbScroll, 1, 0);
                nav.Controls.Add(NavButton("›", () => Step(1)), 2, 0);
                root.Controls.Add(nav, 0, 1);
            }
            else
            {
                root.RowStyles[1] = new RowStyle(SizeType.Absolute, 0);
            }

            var close = new Button
            {
                Text = "Close",
                AutoSize = true,
                Padding = new Padding(30, 3, 30, 3),
                Margin = new Padding(0, 8, 0, 8),
                Anchor = AnchorStyles.None,
                DialogResult = DialogResult.Cancel
            };
            close.Click += (_, _) => Close();
            var closeRow = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                AutoSize = true,
                WrapContents = false,
                FlowDirection = FlowDirection.LeftToRight,
                Padding = new Padding(0, 4, 0, 4)
            };
            closeRow.Controls.Add(close);
            closeRow.Resize += (_, _) =>
            {
                close.Margin = new Padding(Math.Max(0, (closeRow.ClientSize.Width - close.Width) / 2), 8, 0, 8);
            };
            root.Controls.Add(closeRow, 0, 2);
            Controls.Add(root);
            CancelButton = close;
            AcceptButton = close;

            KeyDown += (_, e) =>
            {
                if (_maps.Count < 2)
                    return;
                if (e.KeyCode == Keys.Left)
                {
                    Step(-1);
                    e.Handled = true;
                }
                else if (e.KeyCode == Keys.Right)
                {
                    Step(1);
                    e.Handled = true;
                }
            };
            Shown += (_, _) =>
            {
                LayoutThumbs();
                ScrollToCurrent();
            };
            ShowMap(_index);
        }

        private void Step(int delta)
        {
            if (_maps.Count < 2)
                return;
            int count = _maps.Count;
            ShowMap(((_index + delta) % count + count) % count);
        }

        private void ShowMap(int index)
        {
            _index = index;
            var map = _maps[index];
            Text = _maps.Count == 1
                ? "map_" + map.ID
                : $"map_{map.ID}  ({index + 1}/{_maps.Count})";
            _preview.SetMap(map);
            for (int i = 0; i < _thumbs.Count; i++)
                _thumbs[i].SetSelected(i == index);
            ScrollToCurrent();
        }

        private void LayoutThumbs()
        {
            if (_thumbScroll == null || _thumbScroll.Controls.Count == 0)
                return;
            if (_thumbScroll.Controls[0] is not FlowLayoutPanel strip)
                return;
            int width = strip.Padding.Horizontal;
            foreach (Control child in strip.Controls)
                width += child.Width + child.Margin.Horizontal;
            strip.Width = Math.Max(width, _thumbScroll.ClientSize.Width);
            strip.Height = 88;
        }

        private void ScrollToCurrent()
        {
            if (_thumbScroll == null || _index < 0 || _index >= _thumbs.Count)
                return;
            _thumbScroll.ScrollControlIntoView(_thumbs[_index]);
        }

        private static Button NavButton(string text, Action click)
        {
            var button = new Button
            {
                Text = text,
                Font = new Font("Segoe UI", 16f, FontStyle.Bold),
                AutoSize = false,
                Size = new Size(44, 88),
                MinimumSize = new Size(44, 88),
                Margin = new Padding(4, 4, 4, 4),
                TextAlign = ContentAlignment.MiddleCenter,
                UseVisualStyleBackColor = true
            };
            button.Click += (_, _) => click();
            return button;
        }

        private sealed class PreviewBox : Control
        {
            private Bitmap? _bitmap;

            public PreviewBox()
            {
                DoubleBuffered = true;
                SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint |
                         ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
            }

            public void SetMap(Map map)
            {
                var previous = _bitmap;
                _bitmap = null;
                try
                {
                    _bitmap = ImageUtils.ToBitmap(map.Data.Image);
                }
                catch
                {
                    _bitmap = null;
                }
                previous?.Dispose();
                Invalidate();
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                base.OnPaint(e);
                int size = Math.Max(1, Math.Min(512, Math.Min(ClientSize.Width - 20, ClientSize.Height - 20)));
                int left = (ClientSize.Width - size) / 2;
                int top = (ClientSize.Height - size) / 2;
                var bounds = new Rectangle(left, top, size, size);
                var graphics = e.Graphics;
                graphics.InterpolationMode = InterpolationMode.NearestNeighbor;
                graphics.PixelOffsetMode = PixelOffsetMode.Half;
                graphics.DrawImage(Assets.ItemFrame, bounds);
                if (_bitmap != null)
                    graphics.DrawImage(_bitmap, bounds);
            }

            protected override void Dispose(bool disposing)
            {
                if (disposing)
                    _bitmap?.Dispose();
                base.Dispose(disposing);
            }
        }

        private sealed class ThumbnailBox : PictureBox
        {
            public ThumbnailBox(Map map)
            {
                Size = new Size(72, 72);
                SizeMode = PictureBoxSizeMode.Zoom;
                Margin = new Padding(6, 4, 0, 4);
                BackColor = Color.LightGray;
                BorderStyle = BorderStyle.FixedSingle;
                Cursor = Cursors.Hand;
                try
                {
                    Image = ImageUtils.ToBitmap(map.Data.Image);
                }
                catch
                {
                }
            }

            public void SetSelected(bool selected)
            {
                BackColor = selected ? Color.LightGreen : Color.LightGray;
                Padding = new Padding(selected ? 4 : 0);
            }

            protected override void Dispose(bool disposing)
            {
                if (disposing)
                    Image?.Dispose();
                base.Dispose(disposing);
            }
        }
    }
}
