# Vibe UI Services

This document provides guidance on using the services provided by Vibe UI.

## Table of Contents

- [Toast Service](#toast-service)
- [Dialog Service](#dialog-service)

## Toast Service

The Toast Service allows you to programmatically display toast notifications in your application.

### Setup

1. Register the service in your application:

```csharp
// This is done automatically when calling services.AddVibeUI()
```

2. Add the ToastContainer component to your application layout:

```razor
<ToastContainer Position="bottom-right" MaxToasts="5" />
```

3. Inject the IToastService where needed:

```csharp
@inject Vibe.UI.Services.Toast.IToastService ToastService
```

### Usage

```csharp
// Show a default toast
await ToastService.ShowAsync("Title", "This is a notification message");

// Show a success toast
await ToastService.ShowSuccessAsync("Success", "Operation completed successfully");

// Show an error toast
await ToastService.ShowErrorAsync("Error", "An error occurred");

// Show a warning toast
await ToastService.ShowWarningAsync("Warning", "This action may have consequences");

// Show an info toast
await ToastService.ShowInfoAsync("Info", "Here's some information");

// Show a custom toast with longer duration (10 seconds)
await ToastService.ShowCustomAsync("Custom Toast", "This is a custom toast", "info", null, 10000);
```

## Dialog Service

The Dialog Service allows you to programmatically display modal dialogs in your application.

### Setup

1. Register the service in your application:

```csharp
// This is done automatically when calling services.AddVibeUI()
```

2. Add the DialogContainer component to your application layout:

```razor
<DialogContainer />
```

3. Inject the IDialogService where needed:

```csharp
@inject Vibe.UI.Services.Dialog.IDialogService DialogService
```

### Usage

```csharp
// A message with one button.
await DialogService.ShowAlertAsync("Information", "This is an alert message");

// A yes or no question. True only for the OK button: Cancel, Escape, a click outside and
// the close button all give false.
bool confirmed = await DialogService.ShowConfirmAsync("Confirm Action",
                                                      "Are you sure you want to proceed?",
                                                      "Yes", "No");

// The color of the OK button: DialogTone.Primary (the default), Warning or Destructive.
bool removed = await DialogService.ShowConfirmAsync("Remove the part?", "It cannot be undone.",
                                                    "Remove", "Keep", DialogTone.Destructive);

// A line of text. The text for OK, which may be empty. Null when cancelled or dismissed.
string? name = await DialogService.ShowPromptAsync("User Input", "Please enter your name:", "John Doe");

// Required: OK is disabled until something is entered, and the answer comes back trimmed.
string? why = await DialogService.ShowPromptAsync("Cancel the order", "Why is it cancelled?",
                                                  okText: "Cancel order", required: true,
                                                  tone: DialogTone.Destructive);

// A component of your own, with a typed answer.
DialogResult<string> answer = await DialogService.ShowAsync<ReasonDialog, string>(
    "Remove", new DialogParameters().Add(nameof(ReasonDialog.ItemName), "Part 7"));

if (answer.TryGetValue(out string? reason))
{
    // Answered. Otherwise the dialog was dismissed.
}
```

### Answers and dismissals

A dialog ends in one of two ways: with an answer, or dismissed (Escape, a click outside, the
close button, or the dialog's own cancel). `DialogResult<TResult>` keeps them apart, because
for many types no value could stand for "dismissed": `0` and `false` are answers.

| Member | Gives |
|---|---|
| `IsAnswered`, `IsDismissed` | which way it ended |
| `TryGetValue(out value)` | the answer, if there was one |
| `GetValueOrDefault(whenDismissed)` | the answer, or the value you name |
| `Value` | the answer; throws if the dialog was dismissed |

### Dialogs of your own

A dialog is a component that implements `IDialogContent<TResult>`. The service gives it a
`DialogHandle<TResult>`, and it ends itself through that. The answer's type is part of the
component's type, so `ShowAsync<ReasonDialog, int>` does not compile.

```razor
@implements IDialogContent<string>

<Input TValue="string" @bind-Value="reason" Label="Why?" />
<Button OnClick="@(() => Dialog.Close(reason.Trim()))" Disabled="@string.IsNullOrWhiteSpace(reason)">Remove</Button>
<Button Variant="ButtonVariant.Ghost" OnClick="Dialog.Dismiss">Cancel</Button>

@code {
    [Parameter] public DialogHandle<string> Dialog { get; set; } = default!;
    [Parameter] public string ItemName { get; set; } = "";
    private string reason = "";
}
```

Content can also be written where it is used, and is given the handle:

```razor
DialogResult<int> result = await DialogService.ShowAsync<int>("How many?", dialog =>
    @<div>
        <Button OnClick="@(() => dialog.Close(3))">Three</Button>
        <Button OnClick="dialog.Dismiss">Cancel</Button>
    </div>);
```

A handle belongs to the one dialog it was made for. Used after that dialog has ended it does
nothing, and it never ends a dialog opened later.

### Limits

- One dialog shows at a time. Opening a second while one is open throws.
- With no `<DialogContainer />` listening, showing a dialog throws: nothing would draw it. The
  container has to be interactive and in the same scope as the code that asks. In a Blazor Web
  App with interactive components on static pages, a container in the static layout does not
  count: put it inside the interactive component, or make the layout interactive.
- The service is one for each user (scoped). It cannot be injected into a singleton.
- Give an element in your dialog `data-autofocus` and it takes focus when the dialog opens.
  Otherwise the first focusable element does.

