# Coding Conventions

- Use the existing namespaces and layer separation: Models, Services, Repositories, Views.
- Keep Local and Civitai source rules in distinct methods/paths.
- Prefer small, named helper methods for path discovery and companion matching.
- Normalize paths with Path.GetFullPath and guard relative destinations against traversal.
- Include System.IO when using Path, File, or Directory unless already provided by a global using.
- Use parameterized SQL; never interpolate user text into SQL commands.
- Preserve transactions for multi-row repository changes.
- Use UTC timestamps and round-trip invariant formatting for persisted timestamps.
- Treat nullable paths and optional Full files explicitly; do not pass null into path APIs.
- Keep error messages actionable and include the exact failed source/destination where safe.
- Avoid swallowing rollback/cleanup failures without retaining enough information for recovery.
- Do not silently overwrite an existing destination.
- Keep package versions unchanged unless explicitly approved.
