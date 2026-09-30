# ProgressRunner<T>
ProgressRunner<T> is a WinForms progress dialog designed to execute an operation while displaying its current state to the user.

It supports:
- synchronous operations executed on a worker thread,
- asynchronous operations,
- progress reporting from worker threads,
- cancellation through CancellationToken,
- operation status messages,
- determinate progress bars,
- indeterminate animated spinners,
- completion callbacks,
- exception handling,
- reusable operation state,
- UI-thread-safe progress reporting.

The component is intentionally designed as a UI-owned object. Its lifecycle and configuration belong to the UI thread, while a dedicated set of progress-reporting members can be safely used by the operation running outside the UI thread.

## Overview
A typical operation looks like this:
```
UI thread
    │
    │ McRun()
    ▼
ProgressRunner<T>
    │
    ├── creates CancellationTokenSource
    ├── prepares the UI
    │
    ▼
Operation
    │
    ├── McAction
    ├── McEvAction
    └── McAsyncAction
    │
    ├── progress.McValue
    ├── progress.McStep()
    └── progress.McSetProgress(...)
    │
    ▼
Completion
    │
    ├── Result.correct
    ├── Result.notCorrect
    └── Result.cancel
    │
    ▼
McEvFinish
    │
    ▼
Cleanup
    │
    ▼
Close
```
The component separates operation control from progress reporting.

## Threading Model
ProgressRunner<T> is primarily a UI-thread-owned component.

The general model is:
```
                ProgressRunner<T>
                       │
          ┌────────────┴────────────┐
          │                         │
       UI thread               Operation thread
          │                         │
          │                         ├── McValue
          ├── McRun()               ├── McStep()
          ├── McRunAsync()          └── McSetProgress()
          ├── McCancel()
          ├── McReset()
          ├── configuration
          └── lifecycle
```
## UI-thread operations
The following operations are intended to be controlled from the UI thread:
```
McRun()
McRunAsync()
McCancel()
McReset()
McResetProgress()
McShowProgressBar
McShowCancelButton
McMsgName
```
form lifecycle operations
direct ProgressSpinner control operations
Calling a UI-only operation from another thread may result in InvalidOperationException.

Worker-safe progress reporting
The following members are specifically designed for reporting progress from the operation:
```
progress.McValue = 50;

progress.McStep();

progress.McStep(10);

progress.McSetProgress(
    75,
    "Processing data...");
```
UI updates are marshalled to the WinForms UI thread automatically.

Conceptually:
```
Worker thread
     │
     │ McValue = 50
     ▼
ProgressRunner<T>
     │
     │ InvokeOnUI(...)
     ▼
UI thread
     │
     ▼
ProgressBar.Value = 50
```
The component should not be treated as a general-purpose thread-safe synchronization object.

## Creating a ProgressRunner
The component requires an operation sender of type T.
```
var progress = new ProgressRunner<MyData>(data);
```
An optional constructor parameter allows the progress bar to be enabled initially:
```
var progress =
    new ProgressRunner<MyData>(
        data,
        showProgressBar: true);
```
### Running an Operation
ProgressRunner<T> supports three operation mechanisms:
```
McAsyncAction

McEvAction

McAction
```
When more than one is assigned, the first available mechanism in this order is used.

For predictable configuration, it is recommended to assign only one operation mechanism.

### Synchronous Operations
Use McAction for synchronous operations.
```
progress.McAction = (data, token) =>
{
    for (int i = 0; i < 100; i++)
    {
        token.ThrowIfCancellationRequested();

        ProcessItem(data, i);

        progress.McValue = i + 1;
    }

    return true;
};
```
### McAction has the following signature:
```
Func<T, CancellationToken, bool>
```
The operation is executed through:
```
Task.Run(...)
```
Therefore, synchronous work does not block the UI thread.

The return value determines the operation result:
```
true
    → Result.correct

false
    → Result.notCorrect
```
Run the operation with:
```
progress.McRun();
```
Event-Based Operations
McEvAction provides an event-based alternative to McAction.
```
progress.McEvAction +=
    (sender, parent, token) =>
    {
        for (int i = 0; i < 100; i++)
        {
            token.ThrowIfCancellationRequested();

            ProcessItem(sender, i);

            parent.McValue = i + 1;
        }

        return true;
    };
```
The handler has the following signature:
```
bool DelAction(
    T sender,
    ProgressRunner<T> parent,
    CancellationToken token);
```
Like McAction, the handler is executed through Task.Run.

The parent parameter provides access to the progress-reporting API.

## Asynchronous Operations
Use McAsyncAction when the operation already uses asynchronous APIs.
```
progress.McAsyncAction =
    async (data, parent, token) =>
    {
        for (int i = 0; i < 10; i++)
        {
            token.ThrowIfCancellationRequested();

            await SomeAsyncOperation(token);

            parent.McStep();
        }
    };
```
The delegate type is:
```
Task AsyncActionHandler(
    T sender,
    ProgressRunner<T> parent,
    CancellationToken token);
```
McAsyncAction is not automatically wrapped in Task.Run.

This is intentional.

For example:
```
await DownloadDataAsync(token);
```
should normally remain asynchronous rather than being unnecessarily wrapped in Task.Run.
async does not automatically mean "worker thread". The execution context of the asynchronous operation depends on the implementation of that operation.
CPU-intensive synchronous work inside McAsyncAction should be moved to a worker thread explicitly when appropriate.

For example:
```
progress.McAsyncAction =
    async (data, parent, token) =>
    {
        await Task.Run(
            () => ProcessLargeDataSet(data, token),
            token);
    };
```
Starting the Dialog
### Modal execution
Use McRun() when the progress dialog should behave as a modal dialog.
```
progress.McRun();
```
An owner can optionally be specified:
```
progress.McRun(this);
```
The operation starts when the form is shown.

### Asynchronous execution
Use McRunAsync() when the caller itself is asynchronous.
```
await progress.McRunAsync();
```
An owner can optionally be specified:

await progress.McRunAsync(this);

This allows the caller to continue asynchronously without blocking the calling UI code.

## Cancellation
Cancellation is implemented using CancellationToken.

Every operation receives the token:
```
progress.McAction = (data, token) =>
{
    token.ThrowIfCancellationRequested();

    // Work...

    return true;
};
```
The user can cancel the operation using the Cancel button.
```
Internally, ProgressRunner<T>:
```
disables the Cancel button,

changes the description to Anulowanie...,
```
calls CancellationTokenSource.Cancel(),
```
waits for the operation to finish,

reports Result.cancel.

Recommended cancellation pattern
The recommended pattern is:
```
token.ThrowIfCancellationRequested();
```
For example:
```
progress.McAction = (data, token) =>
{
    foreach (var item in data.Items)
    {
        token.ThrowIfCancellationRequested();

        Process(item);

        progress.McStep();
    }

    return true;
};
```
This allows ProgressRunner<T> to distinguish cancellation from a normal failed result.

Checking cancellation manually
An operation may also check:
```
if (token.IsCancellationRequested)
    return false;
```
However, ThrowIfCancellationRequested() is preferred when cancellation should terminate the operation immediately.

McIsCanceling
The current cancellation state can be inspected through:
```
if (progress.McIsCanceling)
{
    // Cancellation has been requested.
}
```
McIsCanceling represents the cancellation state of the current operation.

For controlling cancellation inside the operation, use the supplied CancellationToken.

Operation Results
The final operation status is available through:
```
progress.McStage
```
The main results are:
```
Result	Meaning
Result.correct	Operation completed successfully
Result.notCorrect	Operation returned false or failed with an exception
Result.cancel	Operation was cancelled
```
Exception Handling
Exceptions thrown by the operation are caught by ProgressRunner<T>.

The exception is stored in:
```
progress.LastException
```
and the operation result becomes:
```
Result.notCorrect
```
Example:
```
progress.McEvFinish +=
    (result, sender, exception) =>
    {
        if (result == Result.correct)
        {
            MessageBox.Show("Operation completed.");
        }
        else if (result == Result.cancel)
        {
            MessageBox.Show("Operation cancelled.");
        }
        else
        {
            MessageBox.Show(
                exception?.Message ??
                "Operation failed.");
        }
    };
```
OperationCanceledException
OperationCanceledException is treated as cancellation when the current operation's cancellation token has been requested.

Conceptually:
```
catch (OperationCanceledException)
    when (token.IsCancellationRequested)
{
    // Result.cancel
}
```
An OperationCanceledException that is not associated with the current cancellation request is treated as a normal exception.

Completion Callback
McEvFinish is raised after the operation has completed.
```
progress.McEvFinish +=
    (result, sender, exception) =>
    {
        switch (result)
        {
            case Result.correct:
                // Success
                break;

            case Result.cancel:
                // Cancellation
                break;

            case Result.notCorrect:
                // Failure
                break;
        }
    };
```
The callback receives:

Result result
T sender
Exception exception

For successful operations:
```
exception == null
```
For cancelled operations:
```
exception == null
```
For failed operations:

### exception

contains the exception when one was generated.

The completion callback is part of the UI lifecycle and is raised on the UI synchronization context.

Progress Reporting
McValue
Set the current progress value with:
```
progress.McValue = 50;
```
The value is automatically constrained to:
```
0 .. McMaximum
```
Example:
```
progress.McMaximum = 500;

for (int i = 0; i < 500; i++)
{
    token.ThrowIfCancellationRequested();

    ProcessItem(i);

    progress.McValue = i + 1;
}
```
### McMaximum
The maximum progress value can be configured with:
```
progress.McMaximum = 100;
```
The minimum effective maximum value is 1.

Example:
```
progress.McMaximum = 500;
```
Then:
```
progress.McValue = 250;
```
represents 50% progress.

### McPercent
The current percentage is available through:
```
int percent = progress.McPercent;
```
For example:
```
progress.McMaximum = 500;
progress.McValue = 250;

int percent = progress.McPercent;
// 50
```
The percentage is calculated from:
```
McValue / McMaximum * 100
```
### McStep
Use McStep() when the operation consists of discrete units of work.
```
progress.McStep();
```
The default increment is 1.

A custom increment can be specified:
```
progress.McStep(10);
```
Example:
```
progress.McMaximum = 10;

for (int i = 0; i < 10; i++)
{
    token.ThrowIfCancellationRequested();

    ProcessBatch();

    progress.McStep();
}
```
### McSetProgress
McSetProgress() allows the progress value and description to be updated together.
```
progress.McSetProgress(
    50,
    "Processing files...");
```
Example:
```
for (int i = 0; i < 100; i++)
{
    token.ThrowIfCancellationRequested();

    ProcessItem(i);

    progress.McSetProgress(
        i + 1,
        $"Processing: {i + 1}%");
}
```
This method is specifically intended for use by the operation thread.

### Progress Styles
ProgressRunner<T> supports two progress styles:
```
ProgressStyle.Determinate
ProgressStyle.Indeterminate
````
Determinate
Use determinate progress when the total amount of work is known.
```
progress.McProgressStyle =
    ProgressStyle.Determinate;

progress.McShowProgressBar = true;

progress.McMaximum = 100;
```
The UI displays a normal WinForms progress bar.

Indeterminate
Use indeterminate progress when the total amount of work or completion percentage is unknown.
```
progress.McProgressStyle =
    ProgressStyle.Indeterminate;

progress.McShowProgressBar = true;
```
The progress bar is replaced by ProgressSpinner.

ProgressSpinner
ProgressSpinner is a custom WinForms control used to display indeterminate progress.

It provides a lightweight animated spinner without relying on the standard progress bar.

Example:
```
progressSpinner1.Start();
```
Stop the animation with:
```
progressSpinner1.Stop();
```
Reset the animation position with:
```
progressSpinner1.Reset();
```
The spinner automatically reacts to:
```
VisibleChanged

EnabledChanged
```
If the control becomes invisible or disabled, the animation stops.

When it becomes visible and enabled again, the spinner can automatically resume.

## ProgressSpinner Configuration
The spinner provides the following properties:
```
Property	Default
SegmentCount	12
Radius	8
LineLength	5
LineWidth	3
SpinnerColor	DimGray
AnimationInterval	80 ms
```
Example:
```
progressSpinner1.SegmentCount = 12;
progressSpinner1.Radius = 8;
progressSpinner1.LineLength = 5;
progressSpinner1.LineWidth = 3;
progressSpinner1.SpinnerColor = Color.DimGray;
progressSpinner1.AnimationInterval = 80;
```
The control enforces reasonable minimum values for its numeric properties.

ProgressSpinner Animation
The spinner uses a WinForms Timer.

Each timer tick advances the active segment:

        ●
    ●       ●

  ●           ●

    ●       ●
        ●

The active segment is drawn with the highest opacity and the remaining segments progressively fade toward the minimum opacity.

The animation is rendered using anti-aliased GDI+ drawing.

UI Messages
The dialog provides a caption and description.

### McMsgName
Sets the main operation name:
```
progress.McMsgName =
    "Import data";
```
McMsgDescription
Sets the current operation description:
```
progress.McMsgDescription =
    "Reading input files...";
```
A description can also be updated together with the progress value:
```
progress.McSetProgress(
    40,
    "Processing records...");
```
## Cancel Button
The Cancel button can be shown or hidden:
```
progress.McShowCancelButton = true;
```
or:
```
progress.McShowCancelButton = false;
```
When cancellation is requested, the button is disabled automatically.

The dialog displays:
```
Anulowanie...
```
while the cancellation request is being processed.

Reset
After an operation has completed, the component can be prepared for another operation using:
```
progress.McReset();
```
Reset performs the following actions:
- clears LastException,
- resets McStage,
- resets the progress value,
- resets the spinner,
- re-enables the Cancel button,
- restores the progress controls.

### McReset() cannot be called while an operation is running.

Example:
```
await progress.McRunAsync();

progress.McReset();
```
The same ProgressRunner<T> instance can then be reused for another operation.

## Lifecycle
The lifecycle of an operation is approximately:
```
McRun()
    │
    ▼
Start()
    │
    ├── create CancellationTokenSource
    ├── reset operation state
    └── prepare UI
    │
    ▼
ExecuteCoreAsync()
    │
    ├── McAsyncAction
    │
    ├── McEvAction
    │
    └── McAction
    │
    ▼
Operation result
    │
    ├── correct
    ├── notCorrect
    └── cancel
    │
    ▼
McEvFinish
    │
    ▼
Cleanup()
    │
    ▼
Close()
```
Internally, only one operation may be active at a time.

Starting another operation while one is already running results in:
```
InvalidOperationException
```
## Closing the Dialog
The dialog handles closing while an operation is running.

If the user attempts to close the form while the operation is active:
- cancellation is requested,
- the close operation is temporarily cancelled,
- the operation is allowed to finish,
- cleanup is performed,
- the dialog closes automatically.
- This prevents the form from being disposed while the operation is still using the progress component.
```
Complete Synchronous Example
var progress =
    new ProgressRunner<MyData>(
        data,
        showProgressBar: true);

progress.McMsgName =
    "Import data";

progress.McProgressStyle =
    ProgressStyle.Determinate;

progress.McMaximum = 100;

progress.McAction =
    (sender, token) =>
    {
        for (int i = 0; i < 100; i++)
        {
            token.ThrowIfCancellationRequested();

            ProcessItem(sender, i);

            progress.McSetProgress(
                i + 1,
                $"Processing: {i + 1}%");
        }

        return true;
    };

progress.McEvFinish +=
    (result, sender, exception) =>
    {
        switch (result)
        {
            case Result.correct:
                MessageBox.Show(
                    "Import completed.");
                break;

            case Result.cancel:
                MessageBox.Show(
                    "Import cancelled.");
                break;

            case Result.notCorrect:
                MessageBox.Show(
                    exception?.Message ??
                    "Import failed.");
                break;
        }
    };

progress.McRun(this);

Complete Asynchronous Example
var progress =
    new ProgressRunner<MyData>(
        data,
        showProgressBar: true);

progress.McMsgName =
    "Downloading data";

progress.McProgressStyle =
    ProgressStyle.Indeterminate;

progress.McAsyncAction =
    async (sender, parent, token) =>
    {
        await DownloadDataAsync(
            sender,
            token);

        token.ThrowIfCancellationRequested();
    };

progress.McEvFinish +=
    (result, sender, exception) =>
    {
        if (result == Result.correct)
        {
            MessageBox.Show(
                "Download completed.");
        }
        else if (result == Result.cancel)
        {
            MessageBox.Show(
                "Download cancelled.");
        }
        else
        {
            MessageBox.Show(
                exception?.Message ??
                "Download failed.");
        }
    };

await progress.McRunAsync(this);

Determinate Processing Example
For operations with a known number of items:

var progress =
    new ProgressRunner<IReadOnlyList<Item>>(
        items,
        showProgressBar: true);

progress.McProgressStyle =
    ProgressStyle.Determinate;

progress.McMaximum =
    items.Count;

progress.McAction =
    (items, token) =>
    {
        foreach (var item in items)
        {
            token.ThrowIfCancellationRequested();

            Process(item);

            progress.McStep();
        }

        return true;
    };

progress.McRun(this);

Indeterminate Processing Example
For operations where the total duration is unknown:

var progress =
    new ProgressRunner<MyData>(
        data,
        showProgressBar: true);

progress.McProgressStyle =
    ProgressStyle.Indeterminate;

progress.McMsgName =
    "Preparing data";

progress.McAsyncAction =
    async (data, parent, token) =>
    {
        await PrepareDataAsync(
            data,
            token);
    };

await progress.McRunAsync(this);

Recommended Worker Pattern
A worker operation should follow this pattern:

progress.McAction =
    (data, token) =>
    {
        foreach (var item in data.Items)
        {
            token.ThrowIfCancellationRequested();

            Process(item);

            progress.McStep();
        }

        return true;
    };
```
The operation should:
- use the supplied CancellationToken,
- periodically check for cancellation,
- report progress through McValue, McStep() or McSetProgress(),
- avoid directly modifying WinForms controls,
- avoid calling UI lifecycle methods from the worker.

# What Not to Do
Do not modify WinForms controls directly from the operation:
```
// Do not do this from a worker thread.

progressBar1.Value = 50;
```
Use:
```
progress.McValue = 50;
```
Do not cancel the operation from a worker thread:

// Do not do this.
```
Task.Run(() =>
{
    progress.McCancel();
});
```
Cancellation should normally be initiated by the UI:
```
progress.McCancel();
```
The operation should respond through its CancellationToken.

Do not create a second cancellation mechanism when the supplied token is sufficient:
```
CancellationToken token
```
should be the primary cancellation mechanism.

Progress Reporting and UI Performance
Progress updates are marshalled to the UI thread.

For very fast operations, avoid reporting every single internal iteration if this would generate an excessive number of UI updates.

For example, instead of:
```
for (int i = 0; i < 1_000_000; i++)
{
    Process(i);
    progress.McValue = i;
}
```
consider reporting periodically:
```
for (int i = 0; i < 1_000_000; i++)
{
    Process(i);

    if (i % 1000 == 0)
    {
        progress.McValue = i;
    }
}
```
The progress UI is intended to communicate meaningful progress to the user, not necessarily every internal operation.

## API Summary
Operation
```
void McRun(IWin32Window owner = null);

Task McRunAsync(IWin32Window owner = null);

Func<T, CancellationToken, bool> McAction { get; set; }

DelAction McEvAction;

AsyncActionHandler McAsyncAction { get; set; }
```
Lifecycle
```
void McCancel();

void McReset();

void McResetProgress();
```
Progress
```
int McValue { get; set; }

int McMaximum { get; set; }

int McPercent { get; }

void McStep(int value = 1);

void McSetProgress(
    int value,
    string description = null);
```
State
```
bool McIsCanceling { get; }

Result McStage { get; }

Exception LastException { get; }
```
UI
```
string McMsgName { get; set; }

string McMsgDescription { get; set; }

bool McShowProgressBar { get; set; }

bool McShowCancelButton { get; set; }

ProgressStyle McProgressStyle { get; set; }
```
Completion
```
event DelFinish McEvFinish;
```
## Design Principles
ProgressRunner<T> follows several design principles.

UI state belongs to the UI thread
The component owns the dialog and its lifecycle.

Operations own their work
The operation decides how the actual work is performed.

Cancellation is cooperative
CancellationToken is used instead of forcibly terminating the worker.

Progress reporting is explicit
Only the dedicated progress-reporting API is intended for use by the operation thread:
```
McValue
McStep()
McSetProgress()
```
Synchronous work is isolated
McAction and McEvAction are executed through Task.Run.

Asynchronous work remains asynchronous
McAsyncAction is not unnecessarily wrapped in Task.Run.

Exceptions are part of the operation result
Operation failures are captured in:
```
LastException
```
and represented by:
```
Result.notCorrect
```
Cancellation is a separate result
A cooperative cancellation results in:
```
Result.cancel
```
rather than being treated as a normal failure.

ProgressSpinner API
ProgressSpinner is available as a standalone WinForms control.

Namespace:
```
mc.UI.Controls
```
Example:
```
var spinner = new ProgressSpinner();

spinner.SegmentCount = 12;
spinner.Radius = 8;
spinner.LineLength = 5;
spinner.LineWidth = 3;
spinner.SpinnerColor = Color.DimGray;
spinner.AnimationInterval = 80;

spinner.Start();

Control methods:

spinner.Start();

spinner.Stop();

spinner.Reset();
```
Properties:
```
spinner.SegmentCount
spinner.Radius
spinner.LineLength
spinner.LineWidth
spinner.SpinnerColor
spinner.AnimationInterval
spinner.IsRunning
```
The spinner automatically stops its timer when disposed.

## Summary
ProgressRunner<T> provides a lightweight WinForms abstraction for operations that need:
- a graphical progress dialog,
- synchronous worker execution,
- asynchronous execution,
- progress reporting,
- cancellation,
- status messages,
- exception handling,
- completion callbacks,
- determinate progress,
- indeterminate progress.

The central design is intentionally simple:
```
UI thread
    │
    ├── control lifecycle
    ├── configuration
    ├── start
    ├── cancel
    └── reset
    │
    ▼
ProgressRunner<T>
    ▲
    │
    └── progress reporting
            │
            ├── McValue
            ├── McStep
            └── McSetProgress
            │
            ▲
            │
     worker / async operation
```
The component does not attempt to make its entire state globally thread-safe. Instead, it defines a clear boundary between UI control and operation progress reporting.

This keeps the threading model predictable while allowing background operations to safely communicate their progress to the WinForms UI.

---

## Requirements

- .NET Framework 4.8
- C# or another compatible .NET development environment

MC.UI.ProgressRunner does not require additional external dependencies.

---

## License

This project is licensed under the MIT License.

See [`LICENSE.txt`](LICENSE.txt) for the complete license text.

Copyright (c) 2026 gohunoff@gmail.com

**Author:** Przemysław Załuska  
**Email:** gohunoff@gmail.com

**GitHub:**  [MC.UI.ProgressRunner on GitHub]https://github.com/GohunOff/CLIApp

MC.UI.ProgressRunner is developed and maintained by the author.

If you find a problem, have a feature request, or would like to contribute, please open an issue in the GitHub repository.
