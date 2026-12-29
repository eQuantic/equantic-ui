- **2026-12-29 · A page's code editor completes and explains C#, and its server answers.** `eQuantic.UI.Code.CSharp` knew C#
  only where .NET runs, a desktop app or a server, and a page's editor had keywords and colours alone. An app now serves a
  project by a name (`UseCodeServer`), and a page that takes `ICodeServer` hands what it opens to its editor, with no
  endpoint and no JavaScript written. Each question is a request of its own that says the lines that differ from the text
  the server has, so the next key ends the one before it on the server too, and a server that started again asks for the
  text and goes on. A list is ranked and cut where it is made, with the ranking of the editor. Each editor has a fork of
  the project (`CSharpProject.Fork`), which shares what was read of the references: ten projects took 175 MB and ten forks
  4.8 MB. Who may ask is stated for each name, and an app that states nothing does not start. What an editor may cost the
  server is `Eq:CodeServer`'s ([#2937](https://github.com/eQuantic/equantic-ui/issues/2937)).
