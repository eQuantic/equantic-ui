# The shell's template

`app-shell.html` is the document every page is served in. It is an embedded resource of the server, `HtmlTemplateEngine`
(`../HtmlTemplateEngine.cs`) reads it, and `UIExtensions` (`../UIExtensions.cs`) fills it for each request. All of it is
the server's own, and internal: an app says what its document holds with `ConfigureHtmlShell` and a page with
`IHandleMetadata`, never by editing a template.

This page is for whoever edits the template.

| Written | What it does |
|---|---|
| `{{Title}}` | The variable's value. A value is written once and never read again, so a placeholder inside one stays text. A placeholder with no variable stays as it is |
| `{{#if IsDevelopment}}…{{/if}}` | What is between, when the condition holds. One may stand inside another |
| `{{#if IsDevelopment}}…{{#else}}…{{/if}}` | The first part, or the second |
| `{{?AppStyles}}…{{/AppStyles}}` | What is between, when the variable has a value |
| `{{!-- … --}}` | A comment for the template's reader. It never reaches the document |

- Every value is written as it is given: what fills it encodes it for where it stands.
- A `<script>`, a `<style>` or a stylesheet link takes `{{NonceAttribute}}`, or an app that sets a content security policy
  refuses it.
