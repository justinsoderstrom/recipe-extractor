# Domain language

The words the code and docs use. Keep names in code consistent with this list.

**Source video**: A publicly accessible cooking video (a YouTube Short today) that a
person submits by link.

**Source link**: A validated, normalized link to a source video. Only links on known
hosts are accepted.

**Extraction job**: One attempt to turn a source video into a recipe document. It moves
through `Queued → Running → Completed | NoRecipeFound | Failed`.
_Avoid_: "AI agent" for the whole workflow; "task" for the job.

**Source material**: Everything fetched for a job that may contain the recipe: title,
caption, and the downloaded media (for speech and on-screen text).

**Recipe**: Ingredients and steps identified in source material. A video may contain
none or several. The app never invents one.

**Recipe document**: The PDF that holds a job's recipes, saved to the NAS.
_Avoid_: "recipe" when you mean the file.

**Module**: A vertical slice of the backend (Ingestion, Processing, Recipes,
Notifications) that owns its data and exposes only its `Contracts`.
