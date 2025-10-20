- [x] Verify that the copilot-instructions.md file in the .github directory is created. (Done by assistant)
- [x] Clarify Project Requirements (Target: .NET 9 URL shortener API with expiration and tests)
- [x] Scaffold the Project (Created solution with API and test projects under src)
- [x] Customize the Project (Implemented URL shortener domain, services, endpoints, and tests)
- [x] Install Required Extensions (No extensions needed)
- [x] Compile the Project (dotnet build succeeded)
- [x] Create and Run Task (Added VS Code tasks and executed build task)
- [x] Launch the Project (Ready to run via "run api" task once connection string is set)
- [x] Ensure Documentation is Complete (README expanded with API reference and persistence notes)

Execution Guidelines:
- Work through each checklist item systematically.
- Keep communication concise and focused.
- Follow development best practices.

Communication Rules:
- Avoid verbose explanations or printing full command outputs.
- Note when a step is skipped (e.g. "No extensions needed").
- Only describe project structure if requested.

Development Rules:
- Use '.' as the working directory unless the user specifies otherwise.
- Avoid adding media or external links unless explicitly requested.
- Use placeholders only with a note that they should be replaced.
- Inform the user when placeholder assets are used.
- Ensure generated components serve a clear purpose within the workflow.
- Request clarification before adding unconfirmed features.
- Use the VS Code API tool only for VS Code extension projects.

Folder Creation Rules:
- Treat the current directory as the project root.
- Include '.' when running terminal commands that operate on the workspace.
- Do not create new folders unless explicitly requested (besides a .vscode folder for tasks).
- If scaffolding commands complain about folder names, inform the user to rename the folder and reopen in VS Code.

Extension Installation Rules:
- Install only extensions mentioned by get_project_setup_info (none required so far).

Project Content Rules:
- Assume "Hello World" only when requirements are unspecified.
- Avoid unnecessary links or integrations.
- Refrain from generating media files unless explicitly requested.
- Call out placeholder media if ever used.
- Keep generated components relevant to the requested workflow.
- Ask for clarification when in doubt about features.

Task Completion Rules:
- Project must scaffold and compile without errors.
- `.github/copilot-instructions.md` must exist and stay current.
- `README.md` must exist and be up to date.
- Provide clear instructions for debugging or launching the project.

Always update checklist progress before starting a new task.
