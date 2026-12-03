<!-- csharp-xaml-graph: generated glossary; edits are replaced on the next update. -->

# C#/XAML Dependency Graph glossary — conventions

This is the dictionary for the **convention violations** the C#/XAML Dependency Graph extension reports. Read it before acting on a `convention-violations.*` export, or on any other file that carries a `conventions` or `violations` list.

Every rule cites Microsoft. A practice Microsoft does not state is not in the catalogue, however common it is elsewhere, so "no violation" means "nothing the platform owner writes down was broken" rather than "this code matches any team's house style".

The catalogue holds 23 rules in 8 categories. Rule ids are stable and never change meaning between releases: match on the id, not on the title, because the title is a sentence that may be reworded.

## How a convention appears in an export

| Export | Where | What it carries |
| --- | --- | --- |
| `convention-violations.json` | `rules[]` | `rule` (the id), `title`, `category`, `severity`, `sources`, `count`, `statement` — one row per rule that found at least one violation, worst first |
| `convention-violations.json` | `violations[]` | `id`, `rule`, `category`, `severity`, `title`, `detail`, `file`, `line`, and `nodeId` when the violation points at a type — one row per place the code breaks the rule |
| `convention-violations.csv` | columns | `rule`, `category`, `severity`, `sources`, `title`, `file`, `line`, `detail` |
| `convention-violations.md` | sections | counts per severity, the rules broken, every violation, and where each rule comes from |

`file` is workspace-relative with forward slashes and `line` is 1-based. `statement` is the rule; `detail` is the sentence the scan wrote about that exact place. `sources` lists the first-party pages with the words the detector was written against.

## How to read the severity

`high`, `medium` and `low` are the catalogue's own weight for the rule, fixed when the rule was written against Microsoft's guidance — not a count and not a probability. Read `high` as "the platform owner states this must not happen", `medium` as a stated convention whose breach rarely changes behaviour, and `low` as advice the same guidance gives.

## Naming

### `naming.interface-prefix` — Interface names begin with I

- **Category**: Naming
- **Severity**: `high`
- **Rule**: An interface is named `I` followed by a PascalCase word.
- **A violation is**: a declared interface whose name does not begin with `I`
- **Quick fix**: none — the correction depends on what the code means
- **Source**:
  - Microsoft Learn — *C# identifier naming rules and conventions*: "Interface names start with a capital `I`." (https://learn.microsoft.com/dotnet/csharp/fundamentals/coding-style/identifier-names)
  - Microsoft Learn — *C# identifier naming rules and conventions*: "When naming an `interface`, use pascal casing in addition to prefixing the name with an `I`." (https://learn.microsoft.com/dotnet/csharp/fundamentals/coding-style/identifier-names)

### `naming.type-pascal` — Type names are PascalCase

- **Category**: Naming
- **Severity**: `high`
- **Rule**: Types are named in PascalCase.
- **A violation is**: a declared type whose name is not PascalCase
- **Quick fix**: none — the correction depends on what the code means
- **Source**:
  - Microsoft Learn — *C# identifier naming rules and conventions*: "Use pascal casing ("PascalCasing") when naming a `class`, `interface`, `struct`, or `delegate` type." (https://learn.microsoft.com/dotnet/csharp/fundamentals/coding-style/identifier-names)
  - Microsoft Learn — *Capitalization Conventions*: "DO use PascalCasing for all public member, type, and namespace names consisting of multiple words." (https://learn.microsoft.com/dotnet/standard/design-guidelines/capitalization-conventions)

### `naming.private-field-underscore` — Private fields are `_camelCase`

- **Category**: Naming
- **Severity**: `high`
- **Rule**: A private instance field is an underscore followed by camelCase.
- **A violation is**: a private instance field that is not written `_camelCase`
- **Quick fix**: offered in the editor for the violation this rule reports
- **Source**:
  - Microsoft Learn — *C# identifier naming rules and conventions*: "Use camel casing ("camelCasing") when naming `private` or `internal` non-constant fields, and prefix them with `_`." (https://learn.microsoft.com/dotnet/csharp/fundamentals/coding-style/identifier-names)
  - dotnet/runtime — *dotnet/runtime coding style*: "We use `_camelCase` for internal and private fields and use `readonly` where possible." (https://github.com/dotnet/runtime/blob/main/docs/coding-guidelines/coding-style.md)

### `naming.static-field-s` — Private static fields are `s_camelCase`

- **Category**: Naming
- **Severity**: `medium`
- **Rule**: A private static field is `s_` followed by camelCase.
- **A violation is**: a private static field that is neither `s_camelCase` nor a constant
- **Quick fix**: none — the correction depends on what the code means
- **Source**:
  - Microsoft Learn — *C# identifier naming rules and conventions*: "When working with `static` fields that are `private` or `internal`, use the `s_` prefix and for thread static use `t_`." (https://learn.microsoft.com/dotnet/csharp/fundamentals/coding-style/identifier-names)

### `naming.constant-pascal` — Constants are PascalCase

- **Category**: Naming
- **Severity**: `medium`
- **Rule**: A constant is named in PascalCase, without an underscore prefix.
- **A violation is**: a const field whose name is not PascalCase
- **Quick fix**: none — the correction depends on what the code means
- **Source**:
  - Microsoft Learn — *C# identifier naming rules and conventions*: "To maintain consistency across all access modifiers, use PascalCase for constant names, both fields and local constants, including `private` and `internal` constants." (https://learn.microsoft.com/dotnet/csharp/fundamentals/coding-style/identifier-names)

### `naming.async-suffix` — Async methods end with Async

- **Category**: Naming
- **Severity**: `high`
- **Rule**: A method that returns a task and awaits asynchronous flow ends with `Async`.
- **A violation is**: an awaited, task-returning method whose name does not end with `Async`
- **Quick fix**: offered in the editor for the violation this rule reports
- **Source**:
  - Microsoft Learn — *Asynchronous programming scenarios*: "The .NET style convention is to add the "Async" suffix to all asynchronous method names." (https://learn.microsoft.com/dotnet/csharp/asynchronous-programming/async-scenarios)
  - Microsoft Learn — *Task-based asynchronous pattern (TAP)*: "Asynchronous methods in TAP include the `Async` suffix after the operation name for methods that return awaitable types" (https://learn.microsoft.com/dotnet/standard/asynchronous-programming-patterns/task-based-asynchronous-pattern-tap)

### `naming.banned-abbreviation` — No abbreviations in names

- **Category**: Naming
- **Severity**: `low`
- **Rule**: Identifiers spell words out; Microsoft allows only widely known abbreviations, and the scan treats `cfg`, `usr`, `msg`, `auth`, `sess`, `rpt` and `ws` as abbreviations rather than words.
- **A violation is**: a type or member whose name carries a banned abbreviation
- **Quick fix**: none — the correction depends on what the code means
- **Source**:
  - Microsoft Learn — *C# identifier naming rules and conventions*: "Avoid using abbreviations or acronyms in names, except for widely known and accepted abbreviations." (https://learn.microsoft.com/dotnet/csharp/fundamentals/coding-style/identifier-names)

### `naming.test-method` — Test names state the method, scenario and expectation

- **Category**: Naming
- **Severity**: `medium`
- **Rule**: A test method name states the method being tested, the scenario, and the expected behaviour, in underscore-separated parts.
- **A violation is**: a test method whose name has fewer than three underscore-separated parts
- **Quick fix**: none — the correction depends on what the code means
- **Source**:
  - Microsoft Learn — *Unit testing best practices for .NET*: "The name of your test should consist of three parts:" (https://learn.microsoft.com/dotnet/core/testing/unit-testing-best-practices)

### `naming.acronym-casing` — Acronyms are capitalised as words

- **Category**: Naming
- **Severity**: `medium`
- **Rule**: An acronym inside a type name is written as a word — `HtmlTag`, not `HTMLTag` — while a two-letter acronym keeps both capitals (`IOStream`).
- **A violation is**: a type name with a run of three or more capital letters
- **Quick fix**: none — the correction depends on what the code means
- **Source**:
  - Microsoft Learn — *Capitalization Conventions*: "The PascalCasing convention, used for all identifiers except parameter names, capitalizes the first character of each word (including acronyms over two letters in length)" (https://learn.microsoft.com/dotnet/standard/design-guidelines/capitalization-conventions)
  - Microsoft Learn — *Capitalization Conventions*: "A special case is made for two-letter acronyms in which both letters are capitalized" (https://learn.microsoft.com/dotnet/standard/design-guidelines/capitalization-conventions)

## File layout

### `layout.file-scoped-namespace` — Namespaces are file-scoped

- **Category**: File layout
- **Severity**: `low`
- **Rule**: A file declares its namespace with a file-scoped declaration (`namespace X;`).
- **A violation is**: a block-scoped `namespace` declaration
- **Quick fix**: offered in the editor for the violation this rule reports
- **Source**:
  - Microsoft Learn — *Common C# code conventions*: "Most code files declare a single namespace. Therefore, our examples should use the file scoped namespace declarations:" (https://learn.microsoft.com/dotnet/csharp/fundamentals/coding-style/coding-conventions)

### `layout.usings-outside-namespace` — `using` directives sit outside the namespace

- **Category**: File layout
- **Severity**: `medium`
- **Rule**: `using` directives sit outside the namespace declaration.
- **A violation is**: a `using` directive inside a namespace block
- **Quick fix**: none — the correction depends on what the code means
- **Source**:
  - Microsoft Learn — *Common C# code conventions*: "Place the using directives outside the namespace declaration" (https://learn.microsoft.com/dotnet/csharp/fundamentals/coding-style/coding-conventions)

## Async

### `async.no-async-void` — `async void` is for event handlers only

- **Category**: Async
- **Severity**: `high`
- **Rule**: `async void` is used only for an event handler.
- **A violation is**: an `async void` method whose signature is not an event handler's
- **Quick fix**: none — the correction depends on what the code means
- **Source**:
  - Microsoft Learn — *Asynchronous programming scenarios*: "Return 'async void' only from event handlers" (https://learn.microsoft.com/dotnet/csharp/asynchronous-programming/async-scenarios)
  - Microsoft Learn — *async (C# reference)*: "Generally, avoid using `async void` methods for code other than event handlers" (https://learn.microsoft.com/dotnet/csharp/language-reference/keywords/async)

## XAML

### `xaml.no-windows-ui-xaml` — Only `Microsoft.UI.Xaml`

- **Category**: XAML
- **Severity**: `high`
- **Rule**: WinUI 3 code uses `Microsoft.UI.Xaml` namespaces; `Windows.UI.Xaml` is never introduced.
- **A violation is**: a reference to `Windows.UI.Xaml`
- **Quick fix**: none — the correction depends on what the code means
- **Source**:
  - Microsoft Learn — *Xamarin.Forms UWP project migration*: "you'll need to replace the `Windows.UI.Xaml` namespace with the `Microsoft.UI.Xaml` namespace." (https://learn.microsoft.com/dotnet/maui/migration/uwp-projects)

### `xaml.themeresource-colours` — Colours come from theme resources

- **Category**: XAML
- **Severity**: `high`
- **Rule**: A colour a page *uses* is a `{ThemeResource}` brush; a literal `#RRGGBB` or `Colors.X` assigned to an attribute that carries a colour is a defect. Showing one — a hex code in `Text` — is not a use, and defining a brush — a keyed `SolidColorBrush`, or any brush inside a resource dictionary — is where the theme itself lives.
- **A violation is**: a literal colour used in markup, not one shown as text or defined for the theme
- **Quick fix**: offered in the editor for the violation this rule reports
- **Source**:
  - Microsoft Learn — *XAML theme resources*: "Theme resources in XAML are a set of resources that apply different values depending on which system theme is active." (https://learn.microsoft.com/windows/apps/develop/platform/xaml/xaml-theme-resources)

### `xaml.no-raw-fontsize` — No raw `FontSize` in markup

- **Category**: XAML
- **Severity**: `high`
- **Rule**: A page never sets a `FontSize` to a number — text and glyph alike take their size from the type ramp. A value that names a resource or a binding is not raw, and a resource dictionary is where the ramp is defined.
- **A violation is**: a numeric `FontSize` in markup, text or glyph
- **Quick fix**: none — the correction depends on what the code means
- **Source**:
  - Microsoft Learn — *Typography*: "To create a clear visual hierarchy in your app, follow the Windows type ramp." (https://learn.microsoft.com/windows/apps/design/signature-experiences/typography)

### `xaml.spacing-scale` — Spacing is on the 4 epx scale

- **Category**: XAML
- **Severity**: `medium`
- **Rule**: Every margin, padding, spacing and size is 0 or one of 4, 8, 12, 16, 24, 32, 40, 48.
- **A violation is**: a spacing value off the scale
- **Quick fix**: none — the correction depends on what the code means
- **Source**:
  - Microsoft Learn — *Alignment, margin, and padding for layout*: "all dimensions, margins, and padding should be in increments of 4 epx" (https://learn.microsoft.com/windows/apps/design/layout/alignment-margin-padding)

### `xaml.pane-display-auto` — `PaneDisplayMode` stays at `Auto`

- **Category**: XAML
- **Severity**: `medium`
- **Rule**: A `NavigationView` leaves `PaneDisplayMode` at its default `Auto`, so the pane adapts to the window.
- **A violation is**: a `NavigationView` that pins `PaneDisplayMode` to something other than `Auto`
- **Quick fix**: none — the correction depends on what the code means
- **Source**:
  - Microsoft Learn — *NavigationView*: "To disable the automatic adaptive behavior, set PaneDisplayMode to a value other than `Auto`." (https://learn.microsoft.com/windows/apps/develop/ui/controls/navigationview)

## MVVM

### `mvvm.thin-codebehind` — Code-behind is UI lifecycle only

- **Category**: MVVM
- **Severity**: `high`
- **Rule**: A page's `.xaml.cs` holds lifecycle boilerplate; a branch, a loop, a `try`, a `catch` or a data call in one is a defect. The application and the shell window are the composition root, not a page behind markup, and are out of scope.
- **A violation is**: a branch, loop, `try`/`catch` or data call in a page's code-behind
- **Quick fix**: none — the correction depends on what the code means
- **Source**:
  - Microsoft Learn — *Model-View-ViewModel (MVVM)*: "Ideally, each view is defined in XAML, with a limited code-behind that does not contain business logic." (https://learn.microsoft.com/dotnet/architecture/maui/mvvm)

### `mvvm.observable-partial` — A generated-members class is `partial`

- **Category**: MVVM
- **Severity**: `high`
- **Rule**: A type using `[ObservableProperty]` or `[RelayCommand]` is declared `partial`, or it will not build.
- **A violation is**: a type with generated members that is not `partial`
- **Quick fix**: none — the correction depends on what the code means
- **Source**:
  - Microsoft Learn — *ObservableProperty attribute*: "annotated fields need to be in a partial class with the necessary `INotifyPropertyChanged` infrastructure." (https://learn.microsoft.com/dotnet/communitytoolkit/mvvm/generators/observableproperty)

## Dependency injection

### `di.centralised-registration` — Services are registered where the host is composed

- **Category**: Dependency injection
- **Severity**: `high`
- **Rule**: Services are registered where the host is composed, not scattered through the application.
- **A violation is**: a service registration outside a dependency-injection file
- **Quick fix**: none — the correction depends on what the code means
- **Source**:
  - Microsoft Learn — *Tutorial: Use dependency injection in .NET*: "Each `services.Add{LIFETIME}<{SERVICE}>` extension method adds (and potentially configures) services. We recommend that apps follow this convention." (https://learn.microsoft.com/dotnet/core/extensions/dependency-injection/usage)

## Data access

### `data.no-credentials` — No credentials or connection strings in source

- **Category**: Data access
- **Severity**: `high`
- **Rule**: A credential, token, salt, key or connection string is never written into source.
- **A violation is**: a connection string or password written into source
- **Quick fix**: none — the correction depends on what the code means
- **Source**:
  - Microsoft Learn — *Safe storage of app secrets in development in ASP.NET Core*: "Never store passwords or other sensitive data in source code or configuration files." (https://learn.microsoft.com/aspnet/core/security/app-secrets)

## Project files

### `project.central-package-versions` — Package versions are central

- **Category**: Project files
- **Severity**: `high`
- **Rule**: With central package management in place, a `PackageReference` carries no `Version`.
- **A violation is**: a `PackageReference` that pins its own version beside `Directory.Packages.props`
- **Quick fix**: none — the correction depends on what the code means
- **Source**:
  - Microsoft Learn — *Central Package Management*: "define `<PackageReference />` elements without the `Version` attribute." (https://learn.microsoft.com/nuget/consume-packages/central-package-management)

### `project.nullable-enabled` — Nullable reference types are enabled

- **Category**: Project files
- **Severity**: `medium`
- **Rule**: The project enables nullable reference types.
- **A violation is**: a project that does not enable nullable reference types
- **Quick fix**: none — the correction depends on what the code means
- **Source**:
  - Microsoft Learn — *Nullable reference types*: "If you're working in an older project, open the `.csproj` and check that the `<PropertyGroup>` contains the following line; add it if it's missing:" (https://learn.microsoft.com/dotnet/csharp/fundamentals/null-safety/nullable-reference-types)

