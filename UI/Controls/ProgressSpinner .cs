using System;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace mc.UI.Controls
{
    [DefaultProperty(nameof(SpinnerColor))]
    public class ProgressSpinner : Control
    {
        private readonly Timer _timer;

        private int _position;

        private int _segmentCount = 12;
        private int _radius = 8;
        private int _lineLength = 5;
        private int _lineWidth = 3;

        private Color _color = Color.DimGray;

        private bool _running;

        #region Properties

        [DefaultValue(12)]
        public int SegmentCount
        {
            get => _segmentCount;

            set
            {
                int newValue =
                    Math.Max(4, value);

                if (_segmentCount == newValue)
                    return;

                _segmentCount = newValue;

                if (_position >= _segmentCount)
                    _position = 0;

                Invalidate();
            }
        }

        [DefaultValue(8)]
        public int Radius
        {
            get => _radius;

            set
            {
                int newValue =
                    Math.Max(1, value);

                if (_radius == newValue)
                    return;

                _radius = newValue;

                Invalidate();
            }
        }

        [DefaultValue(5)]
        public int LineLength
        {
            get => _lineLength;

            set
            {
                int newValue =
                    Math.Max(1, value);

                if (_lineLength == newValue)
                    return;

                _lineLength = newValue;

                Invalidate();
            }
        }

        [DefaultValue(3)]
        public int LineWidth
        {
            get => _lineWidth;

            set
            {
                int newValue =
                    Math.Max(1, value);

                if (_lineWidth == newValue)
                    return;

                _lineWidth = newValue;

                Invalidate();
            }
        }

        [DefaultValue(typeof(Color), "DimGray")]
        public Color SpinnerColor
        {
            get => _color;

            set
            {
                if (_color == value)
                    return;

                _color = value;

                Invalidate();
            }
        }

        [DefaultValue(80)]
        public int AnimationInterval
        {
            get => _timer.Interval;

            set
            {
                int newValue =
                    Math.Max(10, value);

                if (_timer.Interval == newValue)
                    return;

                _timer.Interval = newValue;
            }
        }

        [Browsable(false)]
        [DesignerSerializationVisibility(
            DesignerSerializationVisibility.Hidden)]
        public bool IsRunning =>
            _running;

        #endregion

        #region Constructor

        public ProgressSpinner()
        {
            SetStyle(
                ControlStyles.UserPaint |
                ControlStyles.AllPaintingInWmPaint |
                ControlStyles.OptimizedDoubleBuffer |
                ControlStyles.ResizeRedraw |
                ControlStyles.SupportsTransparentBackColor,
                true);

            SetStyle(
                ControlStyles.Selectable,
                false);

            BackColor =
                Color.Transparent;

            Size =
                new Size(32, 32);

            _timer =
                new Timer
                {
                    Interval = 80
                };

            _timer.Tick +=
                Timer_Tick;

            VisibleChanged +=
                ProgressSpinner_VisibleChanged;

            EnabledChanged +=
                ProgressSpinner_EnabledChanged;
        }

        #endregion

        #region Animation

        public void Start()
        {
            if (IsDisposed || Disposing)
                return;

            if (!Visible || !Enabled)
                return;

            if (_running)
                return;

            _running = true;

            _timer.Start();

            Invalidate();
        }

        public void Stop()
        {
            if (IsDisposed || Disposing)
                return;

            if (!_running)
                return;

            _running = false;

            _timer.Stop();

            Invalidate();
        }

        public void Reset()
        {
            if (IsDisposed || Disposing)
                return;

            _position = 0;

            Invalidate();
        }

        private void Timer_Tick(
            object sender,
            EventArgs e)
        {
            if (!_running)
                return;

            _position++;

            if (_position >= _segmentCount)
                _position = 0;

            Invalidate();
        }

        #endregion

        #region Visibility / Enabled

        private void ProgressSpinner_VisibleChanged(
            object sender,
            EventArgs e)
        {
            UpdateRunningState();
        }

        private void ProgressSpinner_EnabledChanged(
            object sender,
            EventArgs e)
        {
            UpdateRunningState();
        }

        private void UpdateRunningState()
        {
            if (Visible && Enabled)
                Start();
            else
                Stop();
        }

        #endregion

        #region Painting

        protected override void OnPaint(
            PaintEventArgs e)
        {
            base.OnPaint(e);

            Graphics g =
                e.Graphics;

            g.SmoothingMode =
                SmoothingMode.AntiAlias;

            float centerX =
                ClientSize.Width / 2f;

            float centerY =
                ClientSize.Height / 2f;

            float startRadius =
                _radius;

            float endRadius =
                _radius + _lineLength;

            for (int i = 0;
                 i < _segmentCount;
                 i++)
            {
                double angle =
                    (Math.PI * 2.0 / _segmentCount) * i
                    - Math.PI / 2.0;

                float alpha =
                    CalculateAlpha(i);

                int alphaValue =
                    Math.Max(
                        0,
                        Math.Min(
                            255,
                            (int)(255f * alpha)));

                using (Pen pen =
                    new Pen(
                        Color.FromArgb(
                            alphaValue,
                            _color),
                        _lineWidth))
                {
                    pen.StartCap =
                        LineCap.Round;

                    pen.EndCap =
                        LineCap.Round;

                    float x1 =
                        centerX +
                        (float)Math.Cos(angle) *
                        startRadius;

                    float y1 =
                        centerY +
                        (float)Math.Sin(angle) *
                        startRadius;

                    float x2 =
                        centerX +
                        (float)Math.Cos(angle) *
                        endRadius;

                    float y2 =
                        centerY +
                        (float)Math.Sin(angle) *
                        endRadius;

                    g.DrawLine(
                        pen,
                        x1,
                        y1,
                        x2,
                        y2);
                }
            }
        }

        private float CalculateAlpha(
            int index)
        {
            int distance =
                (_position -
                 index +
                 _segmentCount)
                % _segmentCount;

            float alpha =
                1f -
                (float)distance /
                _segmentCount;

            return Math.Max(
                0.15f,
                alpha);
        }

        #endregion

        #region Dispose

        protected override void Dispose(
            bool disposing)
        {
            if (disposing)
            {
                _timer.Stop();
                _timer.Dispose();
            }

            base.Dispose(disposing);
        }

        #endregion
    }
}
