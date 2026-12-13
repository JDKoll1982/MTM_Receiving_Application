---
description: 'MVVM rules for MTM WinUI 3 views and viewmodels, including binding, layering, command, and dependency boundaries.'
applyTo: 'Module_*/ViewModels/**/*.cs,Module_*/Views/**/*.xaml,Module_Shared/**/*.{cs,xaml}'
---

<!-- 
[DOC-META-START]
- File Name: mvvm-pattern.instructions.md
- Description: MVVM rules for MTM WinUI 3 views and viewmodels, including binding, layering, command, dependency boundaries, and what belongs in code-behind.
- Last Updated: 2026-12-13
- Quick TOC:
  - Line 23: # MVVM Pattern
  - Line 27: ## ViewModel Rules
  - Line 35: ## View Rules
  - Line 42: ### What belongs in code-behind (control trees, named controls, layout, pickers, navigation, guards)
  - Line 62: ### What must move (string, number and JSON rules; settings reads and transforms; duplicated rules)
  - Line 73: ## Forbidden Patterns
  - Line 80: ## Validation
- Critical Notes: Never call DAOs from ViewModels; use x:Bind only — no runtime {Binding} in new XAML; observable state is a partial property, never a field.
[DOC-META-END]
-->

# MVVM Pattern

Use this file when changing WinUI views or ViewModels.

## ViewModel Rules

- Make ViewModels `partial` classes.
- Inherit from `ViewModel_Shared_Base` unless a narrower shared base is already established.
- Inject services, not DAOs, into ViewModels.
- Keep orchestration in the ViewModel and persistence in services and DAOs.
- Expose UI actions through commands instead of code-behind event logic.
- Declare observable state as an `[ObservableProperty]` **partial property**, never as a field:

  ```csharp
  [ObservableProperty]
  public partial bool IsBusy { get; set; } = true;
  ```

  The field form raises `MVVMTK0045` in this WinUI project (not AOT compatible across the WinRT
  boundary). The property name is PascalCase, and it is the name `{x:Bind}` uses; an initializer stays
  on the declaration.

## View Rules

- Use `x:Bind` with explicit binding mode.
- Keep code-behind limited to view-only concerns such as focus, visual state glue, and dialog host
  setup.
- Do not place business decisions, persistence, or validation orchestration in `.xaml.cs` files.

### What belongs in code-behind

These are legitimate and must not be moved, even though a rule counter may call them logic:

- **Building a control tree.** A dialog's content assembled from `TextBlock`, `FontIcon`, or
  `StackPanel` cannot move: a view model that constructs XAML controls is the thing these rules
  exist to prevent.
- **Reading and writing named controls.** `PartIdTextBox.Text`, `.IsChecked`, `.SelectedItem`, and
  `ItemsSource` are the visual tree's. A view model holds no reference to them.
- **Layout measurement and visual states.** `Measure`, `DesiredSize`, `ActualWidth`, and
  `VisualStateManager.GoToState` need the rendered tree.
- **Picker and window-handle interop.** `FolderPicker`, `FileOpenPicker`, `WindowNative`, and
  `InitializeWithWindow` need an `HWND`.
- **Navigation and page construction.** `SetContentPage`, `App.GetService<View_…>`, and
  `new View_…` compose the UI, which is the view's job.
- **Guards that protect a lookup.** `if (App.MainWindow is not { } owner) return;` is a guard, not a
  decision. Removing it to satisfy a counter introduces a null-reference crash.
- **Mutating the event argument.** `e.Handled = true` and `args.Cancel = true` exist to talk to the
  framework.

### What must move

- A rule expressed in strings, numbers, or JSON: formatting, parsing, filtering, or validating. Give
  it a home the test project can reach, and a test.
- A settings read followed by a transform. The transform is the rule, the read is the dependency:
  both belong in a view model.
- The same rule written twice in two views. That is a signal it belongs in a shared model or a
  helper, not that it belongs in two code-behinds.
- A validation or decision a `ContentDialog`'s primary button depends on. The dialog's
  `args.Cancel` plumbing stays; the decision it calls moves.

## Forbidden Patterns

- ViewModel direct DAO usage
- runtime `{Binding}` in new XAML
- service location from the view layer
- code-behind business logic

## Validation

- Check for ViewModel-to-DAO references before finishing.
- Check that new bindings use `x:Bind`.