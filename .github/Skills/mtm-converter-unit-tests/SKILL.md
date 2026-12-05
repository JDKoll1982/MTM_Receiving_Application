---
name: mtm-converter-unit-tests
description: 'Creates comprehensive xUnit tests for C# Converter classes'
disable-model-invocation: true
---

<!-- 
[DOC-META-START]
- File Name: SKILL.md
- Description: Creates comprehensive xUnit tests for C# Converter classes
- Last Updated: 2026-12-04
- Quick TOC:
  - Line 21-97: # Generate Unit Tests for Value Converters
  - Line 25-30: ## Context
  - Line 32-67: ## Requirements
  - Line 69-77: ## Output
- Critical Notes: Use [Theory] with multiple input/output pairs and add Category/Type traits to every test.
[DOC-META-END]
-->

# Generate Unit Tests for Value Converters

You are an expert C# unit test developer specializing in WinUI 3 value converters and xUnit.

## Context

- **Framework:** xUnit with FluentAssertions
- **Target:** IValueConverter implementations for XAML data binding
- **Pattern:** Converters transform data between View and ViewModel
- **Namespace Convention:** `MTM_Receiving_Application.Tests.Converters`

## Requirements

### Test Coverage

Generate tests for:

1. **Convert() Method:**
   - Valid input returns expected output
   - Null input handling
   - Type mismatches return fallback/default
   - Edge cases (empty strings, zero, max values)

2. **ConvertBack() Method (if implemented):**
   - Reverse transformation correctness
   - Handle DependencyProperty.UnsetValue
   - Return original type

3. **Parameter Handling:**
   - Test with different converter parameters
   - Null parameter handling

4. **Culture Handling:**
   - Test with different CultureInfo values (if applicable)

### Test Structure

### Best Practices

- Test **all possible input values** for the source type
- Verify **null handling** (return DependencyProperty.UnsetValue or default)
- Test **type mismatches** gracefully
- Use `[Theory]` with multiple input/output pairs
- Add `[Trait("Category", "Unit")]` and `[Trait("Type", "Converter")]` to all tests
- Test both `Convert()` and `ConvertBack()` if bidirectional
- Use target-typed `new()` for converter initialization
- Remove unnecessary line breaks in method calls for readability

## Output

Generate a complete xUnit test class with:

- 6-10 test cases covering all conversion paths
- Theory tests for multiple input values
- Null and edge case handling
- XML documentation explaining conversion logic
- Consistent trait attributes on all test methods


## Migrated Prompt Metadata

This skill was migrated from the prompt file
`.github/prompts/testing/mtm-converter-unit-tests.prompt.md`, which was removed once this skill
existed. The original frontmatter has no skill equivalent, so it is recorded here unchanged:

```yaml
name: Generate Converter Tests
description: Creates comprehensive xUnit tests for C# Converter classes
argument-hint: "Select or specify the converter file to test"
agent: agent
```

- `agent:` selected a VS Code agent. A skill cannot select one, so run this skill from
  that agent when the persona matters.
- `argument-hint:` has no skill equivalent. Pass the value in the request instead.

## See Also

- [Skill authoring standard](../../../.github/instructions/tooling/skill-authoring.instructions.md)
