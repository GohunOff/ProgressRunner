using System;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using mc.UI.E;

namespace mc.UI
{
    /// <summary>
    /// WinForms progress dialog used to execute and monitor an operation.
    /// </summary>
    /// <remarks>
    /// Threading contract:
    /// All public methods and properties that control the Progress instance
    /// must be called from the UI thread.
    ///
    /// The operation executed by <see cref="McAction"/>,
    /// <see cref="McEvAction"/> or <see cref="McAsyncAction"/>
    /// may run asynchronously or on a worker thread.
    ///
    /// Progress updates such as <see cref="McValue"/>,
    /// <see cref="McStep"/> and <see cref="McSetProgress"/>
    /// are safe to call from the operation thread.
    /// </remarks>
    public partial class ProgressRunner<T> : Form
    {
        private int _value;

        private ProgressStyle _progressStyle = ProgressStyle.Determinate;

        private bool _showProgressBar;

        private readonly T _sender;

        private CancellationTokenSource _cts;

        private bool _running;
        //private bool _asyncRunning;
        private bool _finishRaised;

        private Result _stage =
            Result.notCorrect;

        #region Delegates / Events
        //public Func<T, Progress<T>, CancellationToken, Task<bool>> McAction { get; set; }

        //public event Action<Result, T, Exception> McFinished;


        public delegate void DelFinish(
            Result result,
            T sender,
            Exception exception);
        public event DelFinish McEvFinish;
        public delegate bool DelAction(
            T sender,
            ProgressRunner<T> parent,
            CancellationToken token);
        public event DelAction McEvAction;
        public delegate Task AsyncActionHandler(
            T sender,
            ProgressRunner<T> parent,
            CancellationToken token);

        public AsyncActionHandler McAsyncAction { get; set; }
        public Func<T, CancellationToken, bool> McAction { get; set; }
        #endregion

        #region Properties
        public Exception LastException
        {
            get;
            private set;
        }
        private int _maximum = 100;
        public int McMaximum
        {
            get
            {
                return _maximum;
            }

            set
            {
                int maximum = Math.Max(1, value);
                _maximum = maximum;

                InvokeOnUI(() =>
                {
                    progressBar1.Maximum =
                        _maximum;
                    if (progressBar1.Value > maximum)
                    {
                        progressBar1.Value =
                            maximum;
                    }
                });
            }
        }
        /// <summary>
        /// Sets the current progress value.
        /// </summary>
        /// <remarks>
        /// Can be called from the operation/worker thread.
        /// The UI update is marshalled automatically to the UI thread.
        /// </remarks>
        public int McValue
        {
            get => _value;

            set
            {
                int newValue = Math.Max(
                    0,
                    Math.Min(
                        McMaximum,
                        value));

                _value = newValue;

                InvokeOnUI(() =>
                {
                    if (progressBar1.IsDisposed)
                        return;

                    progressBar1.Value =
                        Math.Max(
                            progressBar1.Minimum,
                            Math.Min(
                                progressBar1.Maximum,
                                newValue));
                });
            }
        }
        public bool McIsCanceling =>
            _cts?.IsCancellationRequested ?? false;
        public Result McStage =>
            _stage;
        public int McPercent
        {
            get
            {
                if (_maximum <= 0)
                    return 0;

                return (int)(
                    _value * 100L /
                    _maximum);
            }
        }
        public string McMsgName
        {
            get
            {
                if (IsDisposed)
                    return string.Empty;

                return lblCaption.Text;
            }

            set
            {
                VerifyUIThread();

                lblCaption.Text =
                    value ?? string.Empty;
            }
        }
        public string McMsgDescription
        {
            get
            {
                if (IsDisposed)
                    return string.Empty;

                return lblDescription.Text;
            }

            set
            {
                InvokeOnUI(() =>
                {
                    lblDescription.Text =
                        value ?? string.Empty;
                });
            }
        }
        public bool McShowProgressBar
        {
            get => _showProgressBar;

            set
            {
                VerifyUIThread();

                if (_showProgressBar == value)
                    return;

                _showProgressBar = value;

                UpdateProgressControls();
            }
        }
        private bool _showCancelButton;
        public bool McShowCancelButton
        {
            get => _showCancelButton;

            set
            {
                VerifyUIThread();

                _showCancelButton = value;
                btnCancel.Visible = value;
            }
        }
        public ProgressStyle McProgressStyle
        {
            get => _progressStyle;

            set
            {
                InvokeOnUI(() =>
                {
                    if (_progressStyle == value)
                        return;

                    _progressStyle = value;

                    UpdateProgressControls();
                });
            }
        }
        #endregion

        public ProgressRunner(T sender)
        {
            InitializeComponent();

            _sender = sender;

            _showProgressBar = false;
            _progressStyle = ProgressStyle.Determinate;

            McShowCancelButton = true;

            btnCancel.Visible = true;

            UpdateProgressControls();
        }
        public ProgressRunner(
            T sender,
            bool showProgressBar)
            : this(sender)
        {
            McShowProgressBar =
                showProgressBar;
        }
        #region public metods MC
        public void McRun(IWin32Window owner = null)
        {
            VerifyUIThread();

            Start();

            EventHandler handler = null;

            handler = async (s, e) =>
            {
                Shown -= handler;

                await ExecuteCoreAsync();
            };

            Shown += handler;


            if (owner == null)
                ShowDialog();
            else
                ShowDialog(owner);
        }
        /// <summary>
        /// Starts the operation.
        /// </summary>
        /// <remarks>
        /// Must be called from the UI thread.
        /// </remarks>
        public async Task McRunAsync(IWin32Window owner = null)
        {
            VerifyUIThread();

            Start();


            if (owner == null)
                Show();
            else
                Show(owner);

            await ExecuteCoreAsync();

        }

        public void McResetProgress()
        {
            VerifyUIThread();

            if (progressBar1.Minimum < progressBar1.Maximum)
                progressBar1.Value = progressBar1.Minimum;
        }
        /// <summary>
        /// Advances the current progress value.
        /// </summary>
        /// <remarks>
        /// Can be called from the operation/worker thread.
        /// </remarks>
        public void McStep(int value = 1)
        {
            if (value == 0)
                return;

            McValue = McValue + value;
        }
        public void McSetProgress(
             int value,
             string description = null)
        {
            McValue = value;

            if (description != null)
                McMsgDescription = description;
        }
        public void McReset()
        {
            VerifyUIThread();

            if (_running)
            {
                throw new InvalidOperationException(
                    "Cannot reset Progress while operation is running.");
            }

            LastException = null;
            _stage = Result.notCorrect;
            _value = 0;

            progressBar1.Value =
                progressBar1.Minimum;

            progressSpinner1.Reset();

            btnCancel.Enabled = true;

            UpdateProgressControls();
        }
        /// <summary>
        /// Requests cancellation of the current operation.
        /// </summary>
        /// <remarks>
        /// Must be called from the UI thread.
        /// </remarks>
        public void McCancel()
        {
            VerifyUIThread();

            CancellationTokenSource cts = _cts;

            if (cts == null)
                return;

            try
            {
                if (cts.IsCancellationRequested)
                    return;

                btnCancel.Enabled = false;
                lblDescription.Text = "Anulowanie...";

                cts.Cancel();
            }
            catch (ObjectDisposedException)
            {
                // Operacja zakończyła się w tym samym czasie.
            }
        }
        #endregion

        private void Start()
        {
            if (_running)
            {
                throw new InvalidOperationException(
                    "Operation already running.");
            }

            _running = true;

            _finishRaised = false;

            LastException = null;
            _stage = Result.notCorrect;

            CancellationTokenSource oldCts = _cts;
            _cts = null;

            oldCts?.Dispose();

            _cts = new CancellationTokenSource();

            _value = 0;

            PrepareForRun();
        }

        private void InvokeOnUI(Action action)
        {
            if (action == null)
                return;

            if (IsDisposed || Disposing)
                return;

            try
            {
                if (InvokeRequired)
                    BeginInvoke(action);
                else
                    action();
            }
            catch (ObjectDisposedException)
            {
            }
            catch (InvalidOperationException)
            {
            }
        }

        private void Cleanup()
        {
            CancellationTokenSource cts =
                _cts;

            _cts = null;

            if (cts == null)
                return;

            try
            {
                cts.Dispose();
            }
            catch (ObjectDisposedException)
            {
            }
        }
        private void SafeClose()
        {
            if (IsDisposed || Disposing)
                return;

            try
            {
                if (InvokeRequired)
                {
                    BeginInvoke(
                        new Action(
                            SafeClose));

                    return;
                }

                Close();
            }
            catch (ObjectDisposedException)
            {
            }
            catch (InvalidOperationException)
            {
            }
        }

        private void UpdateProgressControls()
        {
            if (IsDisposed || Disposing)
                return;

            switch (_progressStyle)
            {
                case ProgressStyle.Determinate:

                    progressBar1.Visible =
                        _showProgressBar;

                    progressSpinner1.Visible = false;
                    progressSpinner1.Stop();

                    break;

                case ProgressStyle.Indeterminate:

                    progressBar1.Visible = false;

                    progressSpinner1.Visible =
                        _showProgressBar;

                    if (_showProgressBar)
                        progressSpinner1.Start();
                    else
                        progressSpinner1.Stop();

                    break;

                default:

                    throw new ArgumentOutOfRangeException(
                        nameof(_progressStyle),
                        _progressStyle,
                        null);
            }
        }

        private void PrepareForRun()
        {
            btnCancel.Enabled = true;

            if (McProgressStyle == ProgressStyle.Determinate)
            {
                progressBar1.Value =
                    progressBar1.Minimum;
            }

            progressSpinner1.Reset();

            UpdateProgressControls();
        }
        private void RaiseFinish()
        {
            if (_finishRaised)
                return;

            _finishRaised = true;

            try
            {
                McEvFinish?.Invoke(
                    _stage,
                    _sender,
                    LastException);
            }
            catch (Exception ex)
            {
                LastException = ex;
            }
        }
        private CancellationToken GetToken()
        {
            if (_cts == null)
            {
                throw new InvalidOperationException(
                    "Cancellation token is not initialized.");
            }

            return _cts.Token;
        }
        private async Task ExecuteCoreAsync()
        {
            CancellationToken token = GetToken();
            try
            {
                token.ThrowIfCancellationRequested();

                /*
                 * Priorytet:
                 *
                 * 1. McAsyncAction
                 * 2. McEvAction
                 * 3. McAction
                 */

                if (McAsyncAction != null)
                {
                    await McAsyncAction(
                        _sender,
                        this,
                        token);

                    token.ThrowIfCancellationRequested();

                    _stage = Result.correct;
                }
                else if (McEvAction != null)
                {
                    bool result = await Task.Run(
                        () => McEvAction(
                            _sender,
                            this,
                            token),
                        token);

                    token.ThrowIfCancellationRequested();

                    _stage = result
                        ? Result.correct
                        : Result.notCorrect;
                }
                else if (McAction != null)
                {
                    bool result = await Task.Run(
                        () => McAction(_sender, token),
                        token);

                    token.ThrowIfCancellationRequested();

                    _stage = result
                        ? Result.correct
                        : Result.notCorrect;
                }
                else
                {
                    throw new InvalidOperationException(
                        "No action has been assigned.");
                }
            }
            catch (OperationCanceledException)
               when (token.IsCancellationRequested)
            {
                _stage = Result.cancel;
            }
            catch (Exception ex)
            {
                LastException = ex;
                _stage = Result.notCorrect;
            }
            finally
            {
                _running = false;

                RaiseFinish();

                Cleanup();

                SafeClose();
            }
        }

        private void VerifyUIThread()
        {
            if (InvokeRequired)
            {
                throw new InvalidOperationException(
                    "This operation must be called from the UI thread.");
            }
        }

        #region Button / Closing
        private void btnCancel_Click(
            object sender,
            EventArgs e)
        {
            McCancel();
        }
        protected override void OnFormClosing(
            FormClosingEventArgs e)
        {
            if (_running)
            {
                McCancel();

                e.Cancel = true;

                return;
            }

            base.OnFormClosing(e);
        }
        #endregion

    }
}
