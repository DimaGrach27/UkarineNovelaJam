# Debug console integration

Approved in chat: reuse IngameDebugConsole and connect it to Canvas Debug.

Add an Open Console button inside the debug panel. Reuse the existing singleton;
instantiate the referenced console prefab only when launching without PreInitScene.
Show command help on opening. Register `polaroid.add <amount>` with a named integer
argument, a description and an example. Accept only positive amounts that do not
overflow; persist through SaveService and immediately refresh the camera UI.

Approaches: reusing the installed console was selected over a separate custom UI
because it already provides parsing, command help, suggestions and output.
